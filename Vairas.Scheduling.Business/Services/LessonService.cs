namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// Lessons: booking, moving, cancelling, recording what took place, and reading.
/// </summary>
public sealed class LessonService(
    IUnitOfWork unitOfWork,
    ILessonRepository lessonRepository,
    IReservationClaimRepository reservationClaimRepository,
    ISchedulingAccessService accessService,
    ILessonPlacementService placementService,
    ISchedulingOperationService operationService,
    ISchoolManagementClient schoolManagementClient,
    ILearningTrackingClient learningTrackingClient,
    TimeProvider clock
) : ILessonService
{
    public async Task<LessonDto> CreateAsync(
        CreateLessonCommand request,
        LessonKind kind,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        request = SchedulingRules.LessonReason(request, kind);
        var prior = await operationService.FindRecordedAsync<LessonDto>(
            request.SchoolId,
            operation,
            OperationActions.CreateLesson,
            null,
            new { request, kind },
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var snapshot = await accessService.AuthorizeLessonAsync(request, kind, actor, ct);
        if (!snapshot.Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        await RequireOutstandingRequirement(request, kind, actor, snapshot, ct);
        return await operationService.RunAsync(
            request.SchoolId,
            operation,
            OperationActions.CreateLesson,
            null,
            new { request, kind },
            actor,
            snapshot,
            async (transaction, now) =>
            {
                var lesson = LessonMappings.ToLesson(request, kind, snapshot, now);
                lesson.Reason = request.Reason;
                await placementService.EvaluateAsync(
                    request.SchoolId,
                    [SchedulingRules.Session(lesson, LessonMappings.StudentIds(lesson, snapshot))],
                    [],
                    operation,
                    ct
                );
                placementService.Add(lesson, snapshot, operation, now);
                return LessonMappings.ToDto(lesson);
            },
            ct
        );
    }

    public async Task<LessonDto> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct)
    {
        var lesson = await placementService.ReadAsync(school, id, ct, actor);
        // Administrators read under school authority, so a booking whose participant later lost eligibility stays visible.
        SchoolSnapshot snapshot;
        // AC-045: a lesson the caller is not part of is not disclosed, not even as "forbidden".
        try
        {
            snapshot = await accessService.FindAdministratorAccessAsync(school, actor, ct)
                ?? await accessService.AuthorizeLessonAsync(
                    SchedulingRules.Input(lesson),
                    lesson.Kind,
                    actor,
                    ct,
                    false,
                    false
                );
        }
        catch (ForbiddenException)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await accessService.RequireNoBarrierAsync(snapshot, ct);
        return LessonMappings.ToDto(lesson);
    }

    /// <summary>AC-021: the retained history of a lesson, readable by whoever may read the lesson itself.</summary>
    public async Task<IReadOnlyList<LessonChangeDto>> ListChangesAsync(
        Guid school,
        Guid id,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        await GetAsync(school, id, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return (await lessonRepository.ListChangesAsync(school, id, ct))
            .OrderBy(x => x.Revision)
            .Select(x => new LessonChangeDto(
                x.Revision,
                x.ChangedAt,
                x.PreviousStatus,
                x.PreviousStart,
                x.PreviousEnd,
                x.PreviousTeacherId,
                x.PreviousVehicleId,
                x.PreviousBranchId,
                x.PreviousActualStart,
                x.PreviousActualEnd
            ))
            .ToArray();
    }

    public async Task<LessonDto> RescheduleAsync(
        Guid school,
        Guid id,
        RescheduleLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<LessonDto>(
            school,
            operation,
            OperationActions.Reschedule,
            id,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        SchedulingRules.Revision(request.ExpectedVersion);
        SchedulingRules.Reason(request.Reason);
        var old = await placementService.ReadAsync(school, id, ct, actor);
        var input = SchedulingRules.Input(old) with { StartsAt = request.StartsAt, EndsAt = request.EndsAt };
        var snapshot = await accessService.AuthorizeLessonAsync(input, old.Kind, actor, ct);
        if (!snapshot.Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        return await operationService.RunAsync(
            school,
            operation,
            OperationActions.Reschedule,
            id,
            request,
            actor,
            snapshot,
            async (transaction, now) =>
            {
                var lesson = await lessonRepository.FindAsync(school, id, ct)
                    ?? throw new NotFoundException(FailureReasons.NotFound);
                if (lesson.Revision != request.ExpectedVersion || lesson.Status != LessonStatus.Scheduled)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                var changed = LessonMappings.ToLesson(input, lesson.Kind, snapshot, now);
                changed.Id = id;
                await placementService.EvaluateAsync(
                    school,
                    [SchedulingRules.Session(changed, LessonMappings.StudentIds(changed, snapshot))],
                    [id],
                    operation,
                    ct
                );
                lessonRepository.AddChange(lesson.BeginMaterialChange(request.ExpectedVersion, operation, now));
                lesson.StartsAt = request.StartsAt;
                lesson.EndsAt = request.EndsAt;
                foreach (var claim in await reservationClaimRepository.ListActiveOfLessonAsync(id, ct))
                {
                    claim.Status = ReservationStatus.Released;
                    claim.ReleasedAt = SchedulingRules.NotBefore(now, claim.CreatedAt);
                }
                await transaction.SaveChangesAsync(ct);
                var participants = await lessonRepository.ListActiveParticipantsAsync(id, ct);
                if (
                    lesson.Kind == LessonKind.Theory
                    && (
                        lesson.GroupMembershipRevision != snapshot.MembershipRevision
                        || !participants
                            .Select(x => x.StudentId)
                            .Order()
                            .SequenceEqual(snapshot.Participants.Select(x => x.StudentId).Order())
                    )
                )
                {
                    throw new ConflictException(FailureReasons.RosterChanged);
                }

                foreach (var claim in lesson.ClaimResources(participants, operation, now))
                {
                    reservationClaimRepository.Add(claim);
                }

                placementService.AddEvent(
                    lesson,
                    SchedulingEventTypes.LessonRescheduled,
                    now,
                    old.StartsAt,
                    old.EndsAt
                );
                return LessonMappings.ToDto(lesson);
            },
            ct
        );
    }

    public async Task<LessonDto> CancelAsync(
        Guid school,
        Guid id,
        CancelLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<LessonDto>(
            school,
            operation,
            OperationActions.Cancel,
            id,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        SchedulingRules.Reason(request.Reason);
        SchedulingRules.Revision(request.ExpectedVersion);
        // Releasing a booking needs only school administrator authority, never the participants' current eligibility:
        // otherwise a lesson of a deactivated student or teacher could never be cancelled.
        var old = await placementService.ReadAsync(school, id, ct, actor);
        var snapshot = await accessService.FindAdministratorAccessAsync(school, actor, ct)
            ?? throw new ForbiddenException(FailureReasons.AccessDenied);
        return await operationService.RunAsync(
            school,
            operation,
            OperationActions.Cancel,
            id,
            request,
            actor,
            snapshot,
            async (transaction, now) =>
            {
                var row = await lessonRepository.FindAsync(school, id, ct)
                    ?? throw new NotFoundException(FailureReasons.NotFound);
                if (row.Revision != request.ExpectedVersion || row.Status != LessonStatus.Scheduled)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                lessonRepository.AddChange(row.BeginMaterialChange(request.ExpectedVersion, operation, now));
                row.Status = LessonStatus.Cancelled;
                foreach (var claim in await reservationClaimRepository.ListActiveOfLessonAsync(id, ct))
                {
                    claim.Status = ReservationStatus.Released;
                    claim.ReleasedAt = SchedulingRules.NotBefore(now, claim.CreatedAt);
                }
                placementService.AddEvent(row, SchedulingEventTypes.LessonCancelled, now);
                return LessonMappings.ToDto(row);
            },
            ct
        );
    }

    public async Task<LessonDto> CompleteAsync(
        Guid school,
        Guid id,
        CompleteLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        return await Actual(
            school,
            id,
            request.ExpectedVersion,
            request.ActualStart,
            request.ActualEnd,
            null,
            operation,
            actor,
            ct
        );
    }

    public async Task<LessonDto> CorrectAsync(
        Guid school,
        Guid id,
        CorrectLessonIntervalCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        SchedulingRules.Reason(request.Reason);
        return await Actual(
            school,
            id,
            request.ExpectedVersion,
            request.ActualStart,
            request.ActualEnd,
            request.Reason,
            operation,
            actor,
            ct
        );
    }

    public async Task<TrainingSourceDto> GetTrainingSourceAsync(Guid school, Guid id, CancellationToken ct)
    {
        var x = await placementService.ReadAsync(school, id, ct);
        var valid = x.Status != LessonStatus.Completed || x.ActualStart.HasValue && x.ActualEnd > x.ActualStart;
        return new(
            x.Id,
            x.SchoolId,
            x.Revision,
            x.Kind,
            x.Status == LessonStatus.Completed,
            valid,
            valid ? x.ActualStart : null,
            valid ? x.ActualEnd : null,
            x.GroupMembershipRevision,
            x.TeacherId,
            x.EnrollmentId,
            x.StudentId,
            x.VehicleId,
            x.GroupId
        );
    }

    public async Task<IReadOnlyList<LessonDto>> ListMineAsync(
        Guid school,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        accessService.RequireFresh(actor);
        if (to <= from || to - from > TimeSpan.FromDays(31))
        {
            throw new BadRequestException(FailureReasons.QueryWindowExceeded);
        }

        var access = await schoolManagementClient.AccessAsync(school, actor, ct);
        if (
            !access.Allowed
            || access.ActingUserId != actor.UserId
            || access.SchoolId != school
            || access.ValidUntil <= clock.GetUtcNow()
        )
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await accessService.RequireNoBarrierAsync(access, ct);
        var participating = actor.StudentId is Guid student
            ? (await lessonRepository.ListActiveParticipationsAsync(student, ct)).Select(x => x.LessonId).ToArray()
            : [];
        var rows = await lessonRepository.ListOverlappingOfPersonAsync(
            school,
            from,
            to,
            actor.TeacherId,
            actor.StudentId,
            participating,
            ct
        );
        if (rows.Count > 1000)
        {
            throw new UnprocessableEntityException(FailureReasons.ResultLimitExceeded);
        }

        return rows.OrderBy(x => x.StartsAt).ThenBy(x => x.Id).Select(LessonMappings.ToDto).ToArray();
    }

    /// <summary>Every lesson of the School in the window. Administrators only: they reschedule and cancel any lesson.</summary>
    public async Task<IReadOnlyList<LessonDto>> ListOfSchoolAsync(
        Guid school,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        if (to <= from || to - from > TimeSpan.FromDays(31))
        {
            throw new BadRequestException(FailureReasons.QueryWindowExceeded);
        }

        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await accessService.RequireNoBarrierAsync(access, ct);
        var rows = await lessonRepository.ListOverlappingAsync(school, from, to, ct);
        if (rows.Count > 1000)
        {
            throw new UnprocessableEntityException(FailureReasons.ResultLimitExceeded);
        }

        return rows.OrderBy(x => x.StartsAt).ThenBy(x => x.Id).Select(LessonMappings.ToDto).ToArray();
    }

    /// <summary>
    /// US-010 / AC-024–025: a practical lesson that states an additional-training reason must address a requirement Learning Tracking
    /// still reports as outstanding for that exact enrollment; the free-text reason alone is not proof of applicability.
    /// </summary>
    private async Task RequireOutstandingRequirement(
        CreateLessonCommand request,
        LessonKind kind,
        SchedulingActor actor,
        SchoolSnapshot snapshot,
        CancellationToken ct
    )
    {
        if (request.Reason is null)
        {
            return;
        }
        // A practical lesson is linked to its one enrollment. An additional theory lesson is held for a group, so it is linked
        // to the enrollments of its participants: at least one of them must still owe theory training.
        var enrollments =
            kind == LessonKind.Practical
                ? request.EnrollmentId is Guid one
                    ? [one]
                    : []
                : (snapshot.Participants ?? []).Select(x => x.EnrollmentId).Distinct().Order().ToArray();
        if (enrollments.Length == 0)
        {
            return;
        }

        var outstanding = false;
        foreach (var enrollment in enrollments)
        {
            var evidence = await learningTrackingClient.RequirementAsync(request.SchoolId, enrollment, kind, actor, ct);
            if (
                evidence.SchoolId != request.SchoolId
                || evidence.EnrollmentId != enrollment
                || evidence.Kind != kind
                || evidence.ValidUntil <= clock.GetUtcNow()
            )
            {
                throw new ServiceUnavailableException(FailureReasons.InvalidRequirementEvidence);
            }

            if (evidence.Outstanding)
            {
                outstanding = true;
                break;
            }
        }
        if (!outstanding)
        {
            throw new UnprocessableEntityException(FailureReasons.RequirementNotApplicable);
        }
    }

    private async Task<LessonDto> Actual(
        Guid school,
        Guid id,
        int version,
        DateTimeOffset from,
        DateTimeOffset to,
        string? reason,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<LessonDto>(
            school,
            operation,
            reason is null ? OperationActions.CompleteLesson : OperationActions.CorrectActualInterval,
            id,
            new
            {
                version,
                from,
                to,
                reason,
            },
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        SchedulingRules.Revision(version);
        SchedulingRules.Interval(from, to);
        if (to > clock.GetUtcNow())
        {
            throw new BadRequestException(FailureReasons.FutureActualInterval);
        }

        var old = await placementService.ReadAsync(school, id, ct, actor);
        var snapshot = await accessService.AuthorizeLessonAsync(
            SchedulingRules.Input(old),
            old.Kind,
            actor,
            ct,
            false,
            false
        );
        if (reason is null ? actor.TeacherId != old.TeacherId : !snapshot.CanCorrect)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        var factualInput = SchedulingRules.Input(old) with { StartsAt = from, EndsAt = to };
        var factualSnapshot = await schoolManagementClient.SchoolAsync(factualInput, actor, ct, false);
        SchedulingRules.Snapshot(factualSnapshot, factualInput, actor, clock.GetUtcNow());
        if (
            factualSnapshot.SchoolRevision != snapshot.SchoolRevision
            || factualSnapshot.MembershipRevision != snapshot.MembershipRevision
        )
        {
            throw new ConflictException(FailureReasons.SourceStale);
        }

        return await operationService.RunAsync(
            school,
            operation,
            reason is null ? OperationActions.CompleteLesson : OperationActions.CorrectActualInterval,
            id,
            new
            {
                version,
                from,
                to,
                reason,
            },
            actor,
            snapshot,
            async (transaction, now) =>
            {
                var row = await lessonRepository.FindAsync(school, id, ct)
                    ?? throw new NotFoundException(FailureReasons.NotFound);
                if (
                    row.Revision != version
                    || row.Status != (reason is null ? LessonStatus.Scheduled : LessonStatus.Completed)
                )
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                if (row.ActualStart == from && row.ActualEnd == to)
                {
                    return LessonMappings.ToDto(row);
                }
                // Evaluate physical interval separately without replacing the original planned reservation ledger.
                var check = LessonMappings.ToLesson(
                    SchedulingRules.Input(row) with
                    {
                        StartsAt = from,
                        EndsAt = to,
                    },
                    row.Kind,
                    snapshot,
                    now
                );
                check.Id = id;
                await placementService.EvaluateAsync(
                    school,
                    [SchedulingRules.Session(check, LessonMappings.StudentIds(check, snapshot))],
                    [id],
                    operation,
                    ct,
                    false
                );
                lessonRepository.AddChange(row.BeginMaterialChange(version, operation, now));
                row.Status = LessonStatus.Completed;
                row.ActualStart = from;
                row.ActualEnd = to;
                placementService.AddEvent(row, SchedulingEventTypes.LessonCompleted, now);
                return LessonMappings.ToDto(row);
            },
            ct
        );
    }
}
