namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// The free slots a lesson could take.
/// </summary>
public sealed class AvailabilityService(
    IUnitOfWork unitOfWork,
    ISchedulingRuleVersionRepository schedulingRuleVersionRepository,
    IVehicleBlockRepository vehicleBlockRepository,
    ISchedulingAccessService accessService,
    ISchoolManagementClient schoolManagementClient,
    IReservationAuthority authority,
    TimeProvider clock
) : IAvailabilityService
{
    public async Task<AvailabilityDto> GetAsync(
        CreateLessonCommand template,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        accessService.RequireFresh(actor);
        if (to <= from || to - from > TimeSpan.FromDays(31) || template.EndsAt <= template.StartsAt)
        {
            throw new BadRequestException(FailureReasons.QueryWindowExceeded);
        }

        var duration = template.EndsAt - template.StartsAt;
        if (Math.Ceiling((to - from).TotalMinutes / duration.TotalMinutes) > 1000)
        {
            throw new UnprocessableEntityException(FailureReasons.QueryVolumeExceeded);
        }
        // AC-090: staff permission comes first; a learner does not read the free and busy pattern of instructors and vehicles.
        var staff = await schoolManagementClient.AccessAsync(template.SchoolId, actor, ct);
        if (
            !staff.Allowed
            || staff.SchoolId != template.SchoolId
            || staff.ActingUserId != actor.UserId
            || !(staff.Administrator || staff.TeacherMember)
        )
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        var slots = new List<TimeInterval>();
        for (var start = from; start + duration <= to; start = start.Add(duration))
        {
            var input = template with { StartsAt = start, EndsAt = start + duration };
            try
            {
                var kind = input.GroupId is null ? LessonKind.Practical : LessonKind.Theory;
                var snapshot = await accessService.AuthorizeLessonAsync(input, kind, actor, ct);
                await using var transaction = await unitOfWork.BeginTransactionAsync(input.SchoolId, false, ct);
                await accessService.RequireNoBarrierAsync(snapshot, ct);
                // Availability runs the same checks, without recording evidence or holding reservations.
                var lesson = LessonMappings.ToLesson(input, kind, snapshot, clock.GetUtcNow());
                var rules = (await schedulingRuleVersionRepository.ListApplicableAsync(input.SchoolId, ct))
                    .Select(SchedulingRules.Rule)
                    .ToArray();
                var session = SchedulingRules.Session(lesson, LessonMappings.StudentIds(lesson, snapshot));
                var range = SchedulingRules.AccountingWindow([session], rules);
                var rows = await authority.ReadAsync(
                    input.SchoolId,
                    session.StudentIds,
                    range.From,
                    range.To,
                    ct,
                    [session.TeacherId],
                    session.VehicleId is Guid resource ? [resource] : []
                );
                SchedulingRules.Overlaps(rows.Append(session).ToArray());
                var evaluation = new SchedulingRuleEngine().Evaluate(
                    new(input.SchoolId, rows.Append(session).ToArray(), rules, true, true, true)
                );
                if (evaluation.Problems.Any(x => x.Code == RuleProblemCodes.UnverifiedMandatoryRule))
                {
                    throw new ServiceUnavailableException(FailureReasons.RuleVerificationRequired);
                }

                if (!evaluation.CanCommit)
                {
                    continue;
                }

                if (input.VehicleId is Guid vehicle && await vehicleBlockRepository.HasActiveAsync(vehicle, ct))
                {
                    continue;
                }

                slots.Add(new(start, start + duration));
                if (slots.Count > 1000)
                {
                    throw new UnprocessableEntityException(FailureReasons.ResultLimitExceeded);
                }
            }
            catch (VairasBaseException e)
                when (e is ConflictException || e.Reason.Code == FailureReasons.CrossMidnightSession.Code) { }
        }
        return new(template.SchoolId, slots);
    }
}
