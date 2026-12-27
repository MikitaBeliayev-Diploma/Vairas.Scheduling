namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// What booking or moving a lesson would do, shown to the user of the assistant before they confirm it.
/// </summary>
public sealed class LessonPreviewService(
    IUnitOfWork unitOfWork,
    ILessonRepository lessonRepository,
    ISchedulingRuleVersionRepository schedulingRuleVersionRepository,
    IVehicleBlockRepository vehicleBlockRepository,
    ISchedulingAccessService accessService,
    ILessonPlacementService placementService,
    IVehicleManagementClient vehicleManagementClient,
    IReservationAuthority authority,
    TimeProvider clock
) : ILessonPreviewService
{
    public Task<LessonPreviewDto> BookingPreviewAsync(
        CreateLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        return BookingPreview(request, actor, false, ct);
    }

    public Task<LessonPreviewDto> ReschedulingPreviewAsync(
        Guid school,
        Guid lesson,
        RescheduleLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        return ReschedulingPreview(school, lesson, request, actor, false, ct);
    }

    /// <summary>
    /// Builds the preview again under the writing transaction of the command, reading through it, and refuses the
    /// command when it is no longer the preview the user confirmed.
    /// </summary>
    public async Task VerifyConfirmedAsync(LessonAction action, SchedulingActor actor, CancellationToken ct)
    {
        var current =
            action.Binding.Kind == ConfirmedActionKinds.Booking
                ? await BookingPreview(LessonActionMappings.ToCreateLessonRequest(action), actor, true, ct)
                : await ReschedulingPreview(
                    action.Binding.SchoolId,
                    action.Arguments.GetProperty(ActionArgumentNames.LessonId).GetGuid(),
                    LessonActionMappings.ToRescheduleLessonRequest(action),
                    actor,
                    true,
                    ct
                );
        if (
            current.Kind != action.Binding.Kind
            || LessonActions.Hash(current.Arguments) != LessonActions.Hash(action.Arguments)
            || LessonActions.Hash(current.SourceRevisions) != LessonActions.Hash(action.SourceRevisions)
        )
        {
            throw new ConflictException(FailureReasons.PreviewStale);
        }
    }

    private Task<LessonPreviewDto> BookingPreview(
        CreateLessonCommand request,
        SchedulingActor actor,
        bool insideTransaction,
        CancellationToken ct
    )
    {
        return PreviewAsync(
            SchedulingRules.LessonReason(request, LessonMappings.KindOf(request)),
            null,
            null,
            actor,
            ct,
            insideTransaction
        );
    }

    private async Task<LessonPreviewDto> ReschedulingPreview(
        Guid school,
        Guid lesson,
        RescheduleLessonCommand request,
        SchedulingActor actor,
        bool insideTransaction,
        CancellationToken ct
    )
    {
        SchedulingRules.Revision(request.ExpectedVersion);
        SchedulingRules.Reason(request.Reason);
        var original = await placementService.ReadAsync(school, lesson, ct, actor, insideTransaction);
        if (original.Status != LessonStatus.Scheduled || original.Revision != request.ExpectedVersion)
        {
            throw new ConflictException(FailureReasons.RevisionConflict);
        }

        return await PreviewAsync(
            SchedulingRules.Input(original) with
            {
                StartsAt = request.StartsAt,
                EndsAt = request.EndsAt,
            },
            original,
            request,
            actor,
            ct,
            insideTransaction
        );
    }

    private async Task<LessonPreviewDto> PreviewAsync(
        CreateLessonCommand input,
        Lesson? original,
        RescheduleLessonCommand? move,
        SchedulingActor actor,
        CancellationToken ct,
        bool insideTransaction = false
    )
    {
        var kind = LessonMappings.KindOf(input);
        var snapshot = await accessService.AuthorizeLessonAsync(input, kind, actor, ct, false);
        if (!snapshot.Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
        // Only a practical lesson reserves a vehicle; a theory lesson has no vehicle evidence to bind.
        VehicleSnapshot? vehicle = null;
        if (kind == LessonKind.Practical)
        {
            vehicle = await vehicleManagementClient.VehicleAsync(input, ct);
            if (
                vehicle.VehicleId != input.VehicleId
                || vehicle.SchoolId != input.SchoolId
                || vehicle.TeacherId != input.TeacherId
                || vehicle.BranchId != input.BranchId
                || vehicle.Category != input.Category
                || vehicle.Revision < 1
                || vehicle.ValidUntil <= clock.GetUtcNow()
                || !vehicle.GateSupported
            )
            {
                throw new ServiceUnavailableException(FailureReasons.VehicleGateRequired);
            }

            if (!vehicle.Eligible)
            {
                throw new ConflictException(FailureReasons.ResourceUnavailable);
            }
        }
        // A command that already runs in its writing transaction reads through it: only one is open at a time.
        await using var transaction = insideTransaction
            ? null
            : await unitOfWork.BeginTransactionAsync(input.SchoolId, false, ct);
        await accessService.RequireNoBarrierAsync(snapshot, ct);
        if (original is not null)
        {
            var current = await lessonRepository.FindAsync(input.SchoolId, original.Id, ct)
                ?? throw new NotFoundException(FailureReasons.NotFound);
            if (current.Revision != original.Revision || current.Status != LessonStatus.Scheduled)
            {
                throw new ConflictException(FailureReasons.RevisionConflict);
            }
        }
        var rules = (await schedulingRuleVersionRepository.ListApplicableAsync(input.SchoolId, ct))
            .OrderBy(r => r.Id)
            .Select(SchedulingRules.Rule)
            .ToArray();
        var lesson = LessonMappings.ToLesson(input, kind, snapshot, clock.GetUtcNow());
        var proposed = SchedulingRules.Session(lesson, LessonMappings.StudentIds(lesson, snapshot));
        var range = SchedulingRules.AccountingWindow([proposed], rules);
        var rows = await authority.ReadAsync(
            input.SchoolId,
            proposed.StudentIds,
            range.From,
            range.To,
            ct,
            [proposed.TeacherId],
            proposed.VehicleId is Guid vehicleId ? [vehicleId] : []
        );
        var relevant = rows.Where(r => original is null || r.Id != original.Id).OrderBy(r => r.Id).ToArray();
        SchedulingRules.Overlaps(relevant.Append(proposed).ToArray());
        var evaluation = new SchedulingRuleEngine().Evaluate(
            new(input.SchoolId, relevant.Append(proposed).ToArray(), rules, true, true, true)
        );
        if (
            !evaluation.CanCommit
            && evaluation.Problems.Any(p =>
                p.Code.Contains(RuleProblemCodes.UnverifiedMarker, StringComparison.Ordinal)
            )
        )
        {
            throw new ServiceUnavailableException(FailureReasons.PreviewNotAvailable);
        }

        if (!evaluation.CanCommit)
        {
            throw new ConflictException(
                SchedulingRules.RejectionReason(
                    input.SchoolId,
                    relevant.Append(proposed).ToArray(),
                    rules,
                    FailureReasons.PreviewNotAvailable
                )
            );
        }

        if (vehicle is not null && await vehicleBlockRepository.HasActiveAsync(vehicle.VehicleId, ct))
        {
            throw new ConflictException(FailureReasons.ResourceUnavailable);
        }

        SchedulingRules.Fresh(actor, clock.GetUtcNow());
        if (snapshot.ValidUntil <= clock.GetUtcNow() || vehicle is not null && vehicle.ValidUntil <= clock.GetUtcNow())
        {
            throw new ServiceUnavailableException(FailureReasons.AuthorizationExpired);
        }
        // The basis binds only this school's occupied sessions. Hashing foreign learner sessions let a caller detect
        // non-conflicting foreign calendar changes by re-previewing; any foreign change that matters is re-checked under
        // the write lock at execution and rejected as generic unavailability.
        var basis = Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        snapshot.SchoolRevision,
                        snapshot.MembershipRevision,
                        vehicle?.Revision,
                        lessonRevision = original?.Revision,
                        rules,
                        occupied = relevant.Where(r => r.SchoolId == input.SchoolId),
                    },
                    Wire.Json
                )
            )
        );
        var arguments = original is null
            ? JsonSerializer.SerializeToElement(input, Wire.Json)
            : JsonSerializer.SerializeToElement(
                new
                {
                    schoolId = input.SchoolId,
                    lessonId = original.Id,
                    enrollmentId = input.EnrollmentId,
                    groupId = input.GroupId,
                    expectedVersion = move!.ExpectedVersion,
                    startsAt = move.StartsAt.ToUniversalTime(),
                    endsAt = move.EndsAt.ToUniversalTime(),
                    move.Reason,
                },
                Wire.Json
            );
        return new(
            "scheduling-preview/1",
            original is null ? ConfirmedActionKinds.Booking : ConfirmedActionKinds.Rescheduling,
            arguments,
            JsonSerializer.SerializeToElement(
                new
                {
                    snapshot.SchoolRevision,
                    snapshot.MembershipRevision,
                    vehicleRevision = vehicle?.Revision,
                    lessonRevision = original?.Revision,
                    basis,
                },
                Wire.Json
            ),
            JsonSerializer.SerializeToElement(
                new
                {
                    lessonKind = kind.ToString(),
                    input.SchoolId,
                    input.BranchId,
                    input.EnrollmentId,
                    input.StudentId,
                    input.GroupId,
                    input.TeacherId,
                    input.VehicleId,
                    input.Category,
                    startsAt = input.StartsAt.ToUniversalTime(),
                    endsAt = input.EndsAt.ToUniversalTime(),
                    notice = "Advisory preview; no reservation or business change.",
                },
                Wire.Json
            )
        );
    }
}
