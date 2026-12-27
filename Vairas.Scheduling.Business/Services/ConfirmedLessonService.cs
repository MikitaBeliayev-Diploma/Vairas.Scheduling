namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// Lesson commands the user confirmed in the assistant: running one, and telling what became of it.
/// </summary>
public sealed class ConfirmedLessonService(
    IUnitOfWork unitOfWork,
    ISchedulingOperationRepository schedulingOperationRepository,
    ILessonService lessonService,
    IChatBackendClient chatBackendClient,
    TimeProvider clock,
    SchedulingOptions options
) : IConfirmedLessonService
{
    public async Task<LessonActionReceipt> ExecuteConfirmedAsync(
        LessonAction action,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        if (!options.ConfirmedLessonActionsEnabled)
        {
            throw new ServiceUnavailableException(FailureReasons.LessonActionsDisabled);
        }

        LessonActions.Validate(action);
        var b = action.Binding;
        if (
            actor.IdentityId != b.IdentityId
            || actor.UserId != b.UserId
            || actor.Channel != Channels.Mcp
            || actor.Workload != Channels.McpServerWorkload
            || actor.ConfirmationId != b.PreviewId
            || action.Arguments.GetProperty(ActionArgumentNames.SchoolId).GetGuid() != b.SchoolId
        )
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        actor = actor with { ConfirmedAction = action };
        try
        {
            var result =
                b.Kind == ConfirmedActionKinds.Booking
                    ? await lessonService.CreateAsync(
                        LessonActionMappings.ToCreateLessonRequest(action),
                        LessonMappings.KindOf(LessonActionMappings.ToCreateLessonRequest(action)),
                        b.OperationId,
                        actor,
                        ct
                    )
                    : await lessonService.RescheduleAsync(
                        b.SchoolId,
                        action.Arguments.GetProperty(ActionArgumentNames.LessonId).GetGuid(),
                        LessonActionMappings.ToRescheduleLessonRequest(action),
                        b.OperationId,
                        actor,
                        ct
                    );
            return new(
                b.OperationId,
                OutcomeStatuses.Committed,
                result.LessonId,
                result.Version,
                OutcomeCodes.Committed,
                b.Kind == ConfirmedActionKinds.Booking ? 201 : 200
            );
        }
        catch (VairasBaseException error)
            when (error is not (ServiceUnavailableException or OperationPendingException)
                && error.Reason.Code != FailureReasons.IdempotencyKeyReused.Code
            )
        {
            return await ResolveConfirmedAsync(action, ct, error.Reason.Code);
        }
    }

    public async Task<LessonActionReceipt> ResolveConfirmedAsync(
        LessonAction action,
        CancellationToken ct,
        string rejectionCode = OutcomeCodes.NotExecuted
    )
    {
        LessonActions.Validate(action);
        var b = action.Binding;
        var authorization = await chatBackendClient.AuthorizeActionAsync(new(action, true), ct);
        if (!authorization.Allowed || authorization.ConfirmedAt is null)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        var actor = new SchedulingActor(
            b.IdentityId,
            b.UserId,
            null,
            null,
            Channels.Mcp,
            Channels.McpServerWorkload,
            clock.GetUtcNow().AddSeconds(30),
            b.PreviewId
        );
        var command = OwnerCommand(action);
        var fingerprint = SchedulingRules.Fingerprint(
            command.Action,
            b.SchoolId,
            command.Target,
            command.Payload,
            actor
        );
        // The SAME write lock as Execute: no absence-based decision can race a late commit.
        await using var transaction = await unitOfWork.BeginTransactionAsync(b.SchoolId, true, ct);
        var saved = await schedulingOperationRepository.FindAsync(b.OperationId, ct);
        if (saved is not null)
        {
            if (saved.ActorUserId != b.UserId || saved.Fingerprint != fingerprint)
            {
                throw new ConflictException(FailureReasons.IdempotencyKeyReused);
            }

            if (saved.Status == OperationStatus.Committed)
            {
                if (saved.UserConfirmedAt is null)
                {
                    throw new ServiceUnavailableException(FailureReasons.ConfirmationEvidenceUnavailable);
                }

                var result = Wire.Read<LessonDto>(saved.ResultJson);
                return new(
                    b.OperationId,
                    OutcomeStatuses.Committed,
                    result.LessonId,
                    result.Version,
                    saved.OutcomeCode,
                    saved.HttpStatus
                );
            }
            return saved.Status == OperationStatus.Rejected
                ? new(b.OperationId, OutcomeStatuses.Rejected, Code: saved.OutcomeCode, HttpStatus: saved.HttpStatus)
                : new(b.OperationId, "Unknown", Code: "RECONCILIATION_PENDING");
        }
        var now = clock.GetUtcNow();
        var move =
            b.Kind == ConfirmedActionKinds.Rescheduling ? LessonActionMappings.ToRescheduleLessonRequest(action) : null;
        schedulingOperationRepository.Add(
            new SchedulingOperation
            {
                Id = b.OperationId,
                SchoolId = b.SchoolId,
                ActionType = command.Action,
                ActorUserId = b.UserId,
                Channel = Channels.Mcp,
                Fingerprint = fingerprint,
                TargetLessonId = command.Target,
                ExpectedLessonRevision = move?.ExpectedVersion,
                Reason = move?.Reason
                    ?? (
                        b.Kind == ConfirmedActionKinds.Booking
                            ? LessonActionMappings.ToCreateLessonRequest(action).Reason
                            : null
                    ),
                UserConfirmedAt = authorization.ConfirmedAt,
                StartedAt = now,
                FinishedAt = now,
                Status = OperationStatus.Rejected,
                OutcomeCode = rejectionCode,
                HttpStatus = 409,
                ResultJson = "{}",
            }
        );
        await transaction.CommitAsync(ct);
        return new(b.OperationId, OutcomeStatuses.Rejected, Code: rejectionCode, HttpStatus: 409);
    }

    private static (string Action, Guid? Target, object Payload) OwnerCommand(LessonAction action)
    {
        return action.Binding.Kind == ConfirmedActionKinds.Booking
            ? (
                OperationActions.CreateLesson,
                null,
                new
                {
                    request = LessonActionMappings.ToCreateLessonRequest(action),
                    kind = LessonMappings.KindOf(LessonActionMappings.ToCreateLessonRequest(action)),
                }
            )
            : (
                OperationActions.Reschedule,
                action.Arguments.GetProperty(ActionArgumentNames.LessonId).GetGuid(),
                LessonActionMappings.ToRescheduleLessonRequest(action)
            );
    }
}
