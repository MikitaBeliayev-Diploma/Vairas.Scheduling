namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// The steps of putting a lesson into the schedule that several operations share: reading it for an actor, checking
/// the rules and the conflicts, and storing it with its reservations. The conflict check across all schools is always
/// on; no configuration disables it (AC-018, AC-083, AC-099).
/// </summary>
public sealed class LessonPlacementService(
    IUnitOfWork unitOfWork,
    ILessonRepository lessonRepository,
    IReservationClaimRepository reservationClaimRepository,
    ISchedulingOperationRepository schedulingOperationRepository,
    ISchedulingRuleVersionRepository schedulingRuleVersionRepository,
    IVehicleBlockRepository vehicleBlockRepository,
    IOutboxMessageRepository outboxMessageRepository,
    ISchedulingAccessService accessService,
    ISchoolManagementClient schoolManagementClient,
    IReservationAuthority authority,
    TimeProvider clock
) : ILessonPlacementService
{
    public async Task<Lesson> ReadAsync(
        Guid school,
        Guid id,
        CancellationToken ct,
        SchedulingActor? actor = null,
        bool insideTransaction = false
    )
    {
        SchedulingRules.Id(school);
        SchedulingRules.Id(id);
        if (actor is not null)
        {
            accessService.RequireFresh(actor);
            var access = await schoolManagementClient.AccessAsync(school, actor, ct);
            if (
                !access.Allowed
                || access.SchoolId != school
                || access.ActingUserId != actor.UserId
                || access.ValidUntil <= clock.GetUtcNow()
            )
            {
                throw new NotFoundException(FailureReasons.NotFound);
            }

            SchedulingRules.Fresh(actor, clock.GetUtcNow());
        }
        // A command that already runs in its writing transaction reads through it: only one is open at a time.
        await using var transaction = insideTransaction
            ? null
            : await unitOfWork.BeginTransactionAsync(school, false, ct);
        return await lessonRepository.FindAsync(school, id, ct) ?? throw new NotFoundException(FailureReasons.NotFound);
    }

    /// <param name="reserving">False when a past physical interval is recorded: a vehicle blocked after the lesson took place does not undo the fact.</param>
    public async Task EvaluateAsync(
        Guid school,
        IReadOnlyList<Session> incoming,
        IReadOnlyCollection<Guid> replaced,
        Guid operation,
        CancellationToken ct,
        bool reserving = true
    )
    {
        var rules = (await schedulingRuleVersionRepository.ListApplicableAsync(school, ct))
            .Select(SchedulingRules.Rule)
            .ToArray();
        var range = SchedulingRules.AccountingWindow(incoming, rules);
        var old = await authority.ReadAsync(
            school,
            incoming.SelectMany(x => x.StudentIds).Distinct().ToArray(),
            range.From,
            range.To,
            ct,
            incoming.Select(x => x.TeacherId).Distinct().ToArray(),
            incoming.Where(x => x.VehicleId.HasValue).Select(x => x.VehicleId!.Value).Distinct().ToArray()
        );
        var resulting = old.Where(x => !replaced.Contains(x.Id)).Concat(incoming).ToArray();
        // Ignore unrelated foreign conflicts while including all resources of the authorized school.
        SchedulingRules.Overlaps(resulting);
        var result = new SchedulingRuleEngine().Evaluate(new(school, resulting, rules, true, true, true));
        if (
            !result.CanCommit
            && result.Problems.Any(x => x.Code.Contains(RuleProblemCodes.UnverifiedMarker, StringComparison.Ordinal))
        )
        {
            throw new ServiceUnavailableException(FailureReasons.RuleVerificationRequired);
        }

        if (!result.CanCommit)
        {
            throw new ConflictException(
                SchedulingRules.RejectionReason(school, resulting, rules, FailureReasons.BusinessRuleRejected)
            );
        }

        foreach (
            var vehicle in reserving
                ? incoming.Where(x => x.VehicleId.HasValue).Select(x => x.VehicleId!.Value).Distinct()
                : []
        )
        {
            if (
                !await vehicleBlockRepository.LockVehicleAsync(school, vehicle, ct)
                || await vehicleBlockRepository.HasActiveAsync(vehicle, ct)
            )
            {
                throw new ConflictException(FailureReasons.ResourceUnavailable);
            }
        }
        foreach (var rule in SchedulingOperationRule.ForVerified(operation, result.AppliedRules ?? []))
        {
            schedulingOperationRepository.AddRule(rule);
        }
    }

    public void Add(Lesson lesson, SchoolSnapshot snapshot, Guid operation, DateTimeOffset now)
    {
        lessonRepository.Add(lesson);
        var participants =
            lesson.Kind == LessonKind.Theory
                ? snapshot
                    .Participants.Select(x => new LessonParticipant
                    {
                        LessonId = lesson.Id,
                        EnrollmentId = x.EnrollmentId,
                        StudentId = x.StudentId,
                        MembershipRevision = snapshot.MembershipRevision!.Value,
                    })
                    .ToArray()
                : [];
        foreach (var participant in participants)
        {
            lessonRepository.AddParticipant(participant);
        }

        foreach (var claim in lesson.ClaimResources(participants, operation, now))
        {
            reservationClaimRepository.Add(claim);
        }

        AddEvent(lesson, SchedulingEventTypes.LessonScheduled, now);
    }

    public void AddEvent(
        Lesson lesson,
        string type,
        DateTimeOffset now,
        DateTimeOffset? previousStart = null,
        DateTimeOffset? previousEnd = null
    )
    {
        outboxMessageRepository.Add(SchedulingEvents.Create(lesson, type, now, previousStart, previousEnd));
    }
}
