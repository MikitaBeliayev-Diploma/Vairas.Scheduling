namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// Changes in a school that touch its schedule, agreed with the service that owns schools in two steps.
/// </summary>
public sealed class SchoolTransitionService(
    IUnitOfWork unitOfWork,
    ILessonRepository lessonRepository,
    IAssessmentAppointmentRepository assessmentAppointmentRepository,
    IReservationClaimRepository reservationClaimRepository,
    ISchedulingOperationRepository schedulingOperationRepository,
    ISchedulingRequestRepository schedulingRequestRepository,
    ISchedulingRuleVersionRepository schedulingRuleVersionRepository,
    ISchoolTransitionRepository schoolTransitionRepository,
    IOutboxMessageRepository outboxMessageRepository,
    ISchoolManagementClient schoolManagementClient,
    IReservationAuthority reservationAuthority,
    TimeProvider clock
) : ISchoolTransitionService
{
    public async Task<SchoolTransitionOutcomeDto> PrepareAsync(PrepareSchoolTransitionCommand r, CancellationToken ct)
    {
        SchedulingRules.Id(r.SchoolId);
        SchedulingRules.Id(r.OperationId);
        SchedulingRules.Id(r.ActorUserId);
        SchedulingRules.Id(r.TargetId);
        if (
            r.BeforeRevision < 1
            || r.AfterRevision != r.BeforeRevision + 1
            || r.Rosters.Select(x => x.LessonId).Distinct().Count() != r.Rosters.Length
            || r.TargetKind
                is not (
                    TransitionTargetKinds.School
                    or TransitionTargetKinds.Branch
                    or TransitionTargetKinds.Group
                    or TransitionTargetKinds.Enrollment
                    or TransitionTargetKinds.Membership
                    or TransitionTargetKinds.Teacher
                )
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var hash = Wire.Hash(r);
        await using var transaction = await unitOfWork.BeginTransactionAsync(r.SchoolId, true, ct);
        var prior = await schoolTransitionRepository.FindAsync(r.OperationId, ct);
        if (prior is not null)
        {
            if (prior.Fingerprint != hash)
            {
                throw new ConflictException(FailureReasons.CommandPayloadMismatch);
            }

            return Outcome(prior);
        }
        var barrier = await schoolTransitionRepository.FindBarrierAsync(r.SchoolId, ct);
        if (barrier is not null && (barrier.PendingOperationId is not null || barrier.RevisionFloor > r.BeforeRevision))
        {
            throw new ConflictException(FailureReasons.EligibilityTransitionConflict);
        }

        var lessons = await lessonRepository.ListScheduledEndingAfterAsync(r.SchoolId, r.EffectiveFrom, ct);
        if (r.ReducesEligibility)
        {
            var claims = await reservationClaimRepository.ListActiveEndingAfterAsync(r.SchoolId, r.EffectiveFrom, ct);
            // A branch is busy with its lessons and with the assessments appointed in it.
            var branchInUse =
                r.TargetKind == TransitionTargetKinds.Branch
                && (
                    lessons.Any(x => x.BranchId == r.TargetId)
                    || await assessmentAppointmentRepository.AnyScheduledInBranchEndingAfterAsync(
                        r.SchoolId,
                        r.TargetId,
                        r.EffectiveFrom,
                        ct
                    )
                );
            if (
                r.TargetKind == TransitionTargetKinds.School && claims.Count > 0
                || branchInUse
                || r.TargetKind == TransitionTargetKinds.Group && lessons.Any(x => x.GroupId == r.TargetId)
                || r.ResourceId is Guid resource
                    && claims.Any(x => x.ResourceKey == resource && x.ResourceKind == r.ResourceKind)
            )
            {
                throw new ConflictException(FailureReasons.FutureLessonsExist);
            }
        }
        if (r.Rosters.Length > 0)
        {
            var affected = lessons.Where(x => x.GroupId == r.TargetId).ToArray();
            if (
                r.TargetKind != TransitionTargetKinds.Group
                || !affected.Select(x => x.Id).Order().SequenceEqual(r.Rosters.Select(x => x.LessonId).Order())
                || affected.Any(x => x.StartsAt < r.EffectiveFrom)
            )
            {
                throw new ConflictException(FailureReasons.RosterImpactsChanged);
            }

            var incoming = new List<Session>();
            foreach (var delta in r.Rosters)
            {
                var lesson = affected.Single(x => x.Id == delta.LessonId);
                if (
                    lesson.Revision != delta.ExpectedRevision
                    || delta.MembershipRevision < 1
                    || delta.Participants.Length == 0
                    || delta.Participants.Select(x => x.StudentId).Distinct().Count() != delta.Participants.Length
                    || delta.Participants.Select(x => x.EnrollmentId).Distinct().Count() != delta.Participants.Length
                )
                {
                    throw new ConflictException(FailureReasons.RosterChanged);
                }

                incoming.Add(SchedulingRules.Session(lesson, delta.Participants.Select(x => x.StudentId).ToArray()));
            }
            var rules = (await schedulingRuleVersionRepository.ListApplicableAsync(r.SchoolId, ct))
                .Select(SchedulingRules.Rule)
                .ToArray();
            var range = SchedulingRules.AccountingWindow(incoming, rules);
            var existing = await reservationAuthority.ReadAsync(
                r.SchoolId,
                incoming.SelectMany(x => x.StudentIds).Distinct().ToArray(),
                range.From,
                range.To,
                ct
            );
            var resulting = existing.Where(x => !incoming.Any(i => i.Id == x.Id)).Concat(incoming).ToArray();
            SchedulingRules.Overlaps(resulting);
            if (!new SchedulingRuleEngine().Evaluate(new(r.SchoolId, resulting, rules, true, true, true)).CanCommit)
            {
                throw new ConflictException(FailureReasons.BusinessRuleRejected);
            }
        }
        schedulingOperationRepository.Add(
            new SchedulingOperation
            {
                Id = r.OperationId,
                SchoolId = r.SchoolId,
                ActionType = OperationActions.ChangeGroup,
                ActorUserId = r.ActorUserId,
                Channel = Channels.Internal,
                Fingerprint = hash,
                StartedAt = clock.GetUtcNow(),
                Status = OperationStatus.Pending,
            }
        );
        await transaction.SaveChangesAsync(ct);
        foreach (var delta in r.Rosters)
        {
            var lesson = lessons.Single(x => x.Id == delta.LessonId);
            var existing = (await reservationClaimRepository.ListActiveOfLessonStudentsAsync(lesson.Id, ct))
                .Select(x => x.ResourceKey)
                .ToHashSet();
            foreach (var student in delta.Participants.Select(x => x.StudentId).Where(x => !existing.Contains(x)))
            {
                reservationClaimRepository.Add(
                    new ReservationClaim
                    {
                        Id = Guid.NewGuid(),
                        SchoolId = r.SchoolId,
                        OperationId = r.OperationId,
                        LessonId = lesson.Id,
                        ResourceKind = ResourceKinds.Student,
                        ResourceKey = student,
                        StartsAt = lesson.StartsAt,
                        EndsAt = lesson.EndsAt,
                        Status = ReservationStatus.Active,
                        CreatedAt = clock.GetUtcNow(),
                    }
                );
            }
        }
        if (barrier is null)
        {
            barrier = new SchoolBarrier { SchoolId = r.SchoolId };
            schoolTransitionRepository.AddBarrier(barrier);
        }
        barrier.PendingOperationId = r.OperationId;
        barrier.RevisionFloor = r.AfterRevision;
        foreach (var proposal in await schedulingRequestRepository.ListReadyAsync(r.SchoolId, ct))
        {
            proposal.Status = RequestStatus.Stale;
        }

        var transition = new SchoolTransition
        {
            Id = r.OperationId,
            SchoolId = r.SchoolId,
            BeforeRevision = r.BeforeRevision,
            AfterRevision = r.AfterRevision,
            Fingerprint = hash,
            PayloadJson = Wire.Save(r),
            CreatedAt = clock.GetUtcNow(),
        };
        schoolTransitionRepository.Add(transition);
        await transaction.CommitAsync(ct);
        return Outcome(transition);
    }

    public async Task<SchoolTransitionOutcomeDto> TransitionAsync(
        Guid school,
        Guid operation,
        string decision,
        CancellationToken ct
    )
    {
        if (decision is not (TransitionDecisions.Commit or TransitionDecisions.Abort))
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }
        // No remote call is performed while holding a Scheduling database lock.
        var proof = await schoolManagementClient.DecisionAsync(school, operation, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
        var row = await schoolTransitionRepository.FindAsync(school, operation, ct);
        if (
            row is null
            && decision == TransitionDecisions.Abort
            && proof.SchoolId == school
            && proof.OperationId == operation
            && !proof.LocalApplied
            && proof.State == TransitionStatuses.Aborted
            && proof.AfterRevision == proof.BeforeRevision + 1
            && proof.PayloadHash.Length == 64
        )
        {
            row = new SchoolTransition
            {
                Id = operation,
                SchoolId = school,
                BeforeRevision = proof.BeforeRevision,
                AfterRevision = proof.AfterRevision,
                Fingerprint = proof.PayloadHash,
                Status = TransitionStatuses.Aborted,
                CreatedAt = clock.GetUtcNow(),
            };
            schoolTransitionRepository.Add(row);
            await transaction.CommitAsync(ct);
            return Outcome(row);
        }
        if (row is null)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        if (row.Status != TransitionStatuses.Prepared)
        {
            return Outcome(row);
        }

        if (
            proof.SchoolId != school
            || proof.OperationId != operation
            || proof.PayloadHash != row.Fingerprint
            || proof.BeforeRevision != row.BeforeRevision
            || proof.AfterRevision != row.AfterRevision
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidSchoolDecision);
        }

        if (
            decision == TransitionDecisions.Commit
                ? !proof.LocalApplied
                    || proof.State != TransitionStatuses.LocalApplied && proof.State != TransitionStatuses.Committed
                : proof.LocalApplied || proof.State != TransitionStatuses.Aborted
        )
        {
            throw new ConflictException(FailureReasons.SchoolDecisionNotFinal);
        }

        var request = Wire.Read<PrepareSchoolTransitionCommand>(row.PayloadJson);
        var now = clock.GetUtcNow();
        foreach (var delta in request.Rosters)
        {
            var lesson = await lessonRepository.FindAsync(school, delta.LessonId, ct)
                ?? throw new NotFoundException(FailureReasons.NotFound);
            if (decision == TransitionDecisions.Commit)
            {
                lessonRepository.AddChange(lesson.BeginMaterialChange(delta.ExpectedRevision, operation, now));
                lesson.GroupMembershipRevision = delta.MembershipRevision;
                var participants = await lessonRepository.ListParticipantsAsync(lesson.Id, ct);
                foreach (var p in participants)
                {
                    p.IsActive = false;
                }

                foreach (var p in delta.Participants)
                {
                    var current = participants.SingleOrDefault(x => x.EnrollmentId == p.EnrollmentId);
                    if (current is null)
                    {
                        lessonRepository.AddParticipant(
                            new LessonParticipant
                            {
                                LessonId = lesson.Id,
                                EnrollmentId = p.EnrollmentId,
                                StudentId = p.StudentId,
                                MembershipRevision = delta.MembershipRevision,
                            }
                        );
                    }
                    else
                    {
                        if (current.StudentId != p.StudentId)
                        {
                            throw new ConflictException(FailureReasons.IdentityChanged);
                        }

                        current.IsActive = true;
                        current.MembershipRevision = delta.MembershipRevision;
                    }
                }
                foreach (var claim in await reservationClaimRepository.ListActiveOfLessonStudentsAsync(lesson.Id, ct))
                {
                    if (!delta.Participants.Any(x => x.StudentId == claim.ResourceKey))
                    {
                        claim.Status = ReservationStatus.Released;
                        claim.ReleasedAt = SchedulingRules.NotBefore(now, claim.CreatedAt);
                    }
                }

                outboxMessageRepository.Add(
                    SchedulingEvents.Create(lesson, SchedulingEventTypes.LessonParticipantsChanged, now)
                );
            }
            else
            {
                foreach (
                    var claim in await reservationClaimRepository.ListActiveOfLessonByOperationAsync(
                        lesson.Id,
                        operation,
                        ct
                    )
                )
                {
                    claim.Status = ReservationStatus.Released;
                    claim.ReleasedAt = SchedulingRules.NotBefore(now, claim.CreatedAt);
                }
            }
        }
        row.Status = decision == TransitionDecisions.Commit ? TransitionStatuses.Committed : TransitionStatuses.Aborted;
        var barrier = await schoolTransitionRepository.FindBarrierAsync(school, ct)
            ?? throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        if (barrier.PendingOperationId != operation)
        {
            throw new ConflictException(FailureReasons.RevisionConflict);
        }

        barrier.PendingOperationId = null;
        barrier.RevisionFloor = decision == TransitionDecisions.Commit ? row.AfterRevision : row.BeforeRevision;
        var op = await schedulingOperationRepository.FindAsync(operation, ct)
            ?? throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        op.Status = decision == TransitionDecisions.Commit ? OperationStatus.Committed : OperationStatus.Rejected;
        op.FinishedAt = now;
        op.OutcomeCode = row.Status;
        op.ResultJson = Wire.Save(Outcome(row));
        op.HttpStatus = 200;
        await transaction.CommitAsync(ct);
        return Outcome(row);
    }

    public async Task<SchoolTransitionOutcomeDto> GetOutcomeAsync(Guid school, Guid operation, CancellationToken ct)
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return Outcome(
            await schoolTransitionRepository.FindAsync(school, operation, ct)
                ?? throw new NotFoundException(FailureReasons.NotFound)
        );
    }

    public async Task<IReadOnlyList<LessonDto>> ListImpactsAsync(
        Guid school,
        string kind,
        Guid target,
        DateTimeOffset from,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var rows = await lessonRepository.ListScheduledEndingAfterAsync(school, from, ct);
        return rows.Where(x =>
                kind == TransitionTargetKinds.School
                || kind == TransitionTargetKinds.Group && x.GroupId == target
                || kind == TransitionTargetKinds.Teacher && x.TeacherId == target
                || kind == TransitionTargetKinds.Branch && x.BranchId == target
                || kind == TransitionTargetKinds.Enrollment && x.EnrollmentId == target
            )
            .Select(LessonMappings.ToDto)
            .ToArray();
    }

    private static SchoolTransitionOutcomeDto Outcome(SchoolTransition t)
    {
        return new(t.Id, t.SchoolId, t.Status, t.AfterRevision);
    }
}
