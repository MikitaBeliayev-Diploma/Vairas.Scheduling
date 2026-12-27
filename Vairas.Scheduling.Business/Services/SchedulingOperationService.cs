namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// The journal of commands: a command runs once under its operation id, and a repeat gets the recorded outcome.
/// </summary>
public sealed class SchedulingOperationService(
    IUnitOfWork unitOfWork,
    IReservationClaimRepository reservationClaimRepository,
    ISchedulingOperationRepository schedulingOperationRepository,
    ISchedulingAccessService accessService,
    ILessonPreviewService previewService,
    ISchoolManagementClient schoolManagementClient,
    IChatBackendClient chatBackendClient,
    TimeProvider clock
) : ISchedulingOperationService
{
    public async Task<SchedulingOperationDto> GetAsync(
        Guid school,
        Guid id,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        accessService.RequireFresh(actor);
        var access = await schoolManagementClient.AccessAsync(school, actor, ct);
        if (!access.Allowed || access.ActingUserId != actor.UserId || access.ValidUntil <= clock.GetUtcNow())
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var x = await schedulingOperationRepository.FindAsync(school, id, ct);
        if (x is null || x.ActorUserId != actor.UserId && !access.Administrator)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var lessons = (await reservationClaimRepository.ListOfLessonsByOperationAsync(id, ct))
            .Select(c => c.LessonId!.Value)
            .Concat(x.ResultLessonId is Guid result ? [result] : [])
            .Distinct()
            .ToArray();
        return new(id, x.Status, lessons, x.OutcomeCode);
    }

    public async Task<(bool Found, T? Value)> FindRecordedAsync<T>(
        Guid school,
        Guid operation,
        string action,
        Guid? target,
        object payload,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        accessService.RequireFresh(actor);
        SchedulingRules.Id(school);
        SchedulingRules.Id(operation);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var saved = await schedulingOperationRepository.FindAsync(school, operation, ct);
        if (saved is null)
        {
            return (false, default);
        }

        var access = await schoolManagementClient.AccessAsync(school, actor, ct);
        SchedulingRules.Fresh(actor, clock.GetUtcNow());
        if (
            !access.Allowed
            || access.SchoolId != school
            || access.ActingUserId != actor.UserId
            || access.ValidUntil <= clock.GetUtcNow()
        )
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var allowed = action switch
        {
            OperationActions.CompleteLesson => access.TeacherMember,
            OperationActions.CorrectActualInterval => access.CanCorrect,
            OperationActions.PublishRule => access.Administrator && access.RuleOwner,
            _ => access.Administrator,
        };
        if (!allowed)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        var fingerprint = SchedulingRules.Fingerprint(action, school, target, payload, actor);
        if (saved.Fingerprint != fingerprint || saved.ActorUserId != actor.UserId)
        {
            throw new ConflictException(FailureReasons.IdempotencyKeyReused);
        }

        if (saved.Status == OperationStatus.Committed && actor.Channel == Channels.Mcp && saved.UserConfirmedAt is null)
        {
            throw new ServiceUnavailableException(FailureReasons.ConfirmationEvidenceUnavailable);
        }

        return (true, Replay<T>(saved, fingerprint, actor));
    }

    public async Task<T> RunAsync<T>(
        Guid school,
        Guid operation,
        string action,
        Guid? target,
        object payload,
        SchedulingActor actor,
        SchoolSnapshot snapshot,
        Func<IUnitOfWorkTransaction, DateTimeOffset, Task<T>> work,
        CancellationToken ct
    )
    {
        accessService.RequireFresh(actor);
        SchedulingRules.Id(operation);
        var fingerprint = SchedulingRules.Fingerprint(action, school, target, payload, actor);
        var (reason, expected) = CommandMetadata(payload);
        DateTimeOffset? confirmedAt =
            actor.Channel == Channels.Mcp
                ? await chatBackendClient.ConfirmAsync(actor, operation, fingerprint, ct)
                : null;
        try
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
            SchedulingRules.Fresh(actor, clock.GetUtcNow());
            if (snapshot.ValidUntil <= clock.GetUtcNow())
            {
                throw new ServiceUnavailableException(FailureReasons.AuthorizationExpired);
            }

            await accessService.RequireNoBarrierAsync(snapshot, ct);
            var saved = await schedulingOperationRepository.FindAsync(operation, ct);
            if (saved is not null)
            {
                return Replay<T>(saved, fingerprint, actor);
            }

            if (actor.ConfirmedAction is not null)
            {
                await previewService.VerifyConfirmedAsync(actor.ConfirmedAction, actor, ct);
            }

            var currentTime = clock.GetUtcNow();
            var now = new DateTimeOffset(currentTime.Ticks - currentTime.Ticks % 10, TimeSpan.Zero);
            var op = new SchedulingOperation
            {
                Id = operation,
                SchoolId = school,
                ActionType = action,
                ActorUserId = actor.UserId,
                Channel = actor.Channel,
                Fingerprint = fingerprint,
                Reason = reason,
                UserConfirmedAt = confirmedAt,
                StartedAt = now,
                Status = OperationStatus.Pending,
                TargetLessonId = action
                    is OperationActions.Reschedule
                        or OperationActions.Cancel
                        or OperationActions.CompleteLesson
                        or OperationActions.CorrectActualInterval
                    ? target
                    : null,
                ExpectedLessonRevision = action
                    is OperationActions.Reschedule
                        or OperationActions.Cancel
                        or OperationActions.CompleteLesson
                        or OperationActions.CorrectActualInterval
                    ? expected
                    : null,
                TargetAppointmentId = action == OperationActions.CancelAssessment ? target : null,
                RequestId = action
                    is OperationActions.SubmitRequest
                        or OperationActions.GenerateProposal
                        or OperationActions.ConfirmSchedule
                        or OperationActions.ReviseDraft
                    ? target
                    : null,
                RequestRevision = action
                    is OperationActions.SubmitRequest
                        or OperationActions.GenerateProposal
                        or OperationActions.ConfirmSchedule
                        or OperationActions.ReviseDraft
                    ? expected
                    : null,
            };
            schedulingOperationRepository.Add(op);
            await transaction.SaveChangesAsync(ct);
            var result = await work(transaction, now);
            if (result is LessonDto lessonResult)
            {
                op.ResultLessonId = lessonResult.LessonId;
            }

            if (result is AssessmentAppointmentDto appointmentResult)
            {
                op.ResultAppointmentId = appointmentResult.AppointmentId;
            }

            op.ResultJson = Wire.Save(result);
            op.Status = OperationStatus.Committed;
            op.FinishedAt = clock.GetUtcNow();
            op.OutcomeCode = OutcomeCodes.Committed;
            op.HttpStatus = action
                is OperationActions.CreateLesson
                    or OperationActions.CreateAssessment
                    or OperationActions.CreateDraft
                    or OperationActions.PublishRule
                ? 201
                : 200;
            SchedulingRules.Fresh(actor, clock.GetUtcNow());
            if (snapshot.ValidUntil <= clock.GetUtcNow())
            {
                throw new ServiceUnavailableException(FailureReasons.AuthorizationExpired);
            }

            if (actor.ConfirmedAction is not null)
            {
                await chatBackendClient.ConfirmAsync(actor, operation, fingerprint, ct);
            }

            await transaction.CommitAsync(ct);
            return result;
        }
        catch (VairasBaseException error)
            when (error is not (ServiceUnavailableException or OperationPendingException)
                && error.Reason.Code != FailureReasons.IdempotencyKeyReused.Code
            )
        {
            // The failed transaction is disposed/rolled back before recording a stable rejection.
            await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
            var prior = await schedulingOperationRepository.FindAsync(operation, ct);
            if (prior is not null)
            {
                return Replay<T>(prior, fingerprint, actor);
            }

            schedulingOperationRepository.Add(
                new SchedulingOperation
                {
                    Id = operation,
                    SchoolId = school,
                    ActionType = action,
                    ActorUserId = actor.UserId,
                    Channel = actor.Channel,
                    Fingerprint = fingerprint,
                    Reason = reason,
                    StartedAt = clock.GetUtcNow(),
                    FinishedAt = clock.GetUtcNow(),
                    Status = OperationStatus.Rejected,
                    OutcomeCode = error.Reason.Code,
                    HttpStatus = SchedulingErrors.OutcomeStatus(error),
                    ResultJson = "{}",
                }
            );
            await transaction.CommitAsync(ct);
            throw;
        }
    }

    private static (string? Reason, int? ExpectedRevision) CommandMetadata(object payload)
    {
        var command = System.Text.Json.JsonSerializer.SerializeToElement(payload, Wire.Json);
        var reason =
            command.TryGetProperty("reason", out var reasonProperty)
            && reasonProperty.ValueKind == System.Text.Json.JsonValueKind.String
                ? reasonProperty.GetString()
            : command.TryGetProperty("request", out var lessonCommand)
            && lessonCommand.ValueKind == System.Text.Json.JsonValueKind.Object
            && lessonCommand.TryGetProperty("reason", out var lessonReason)
            && lessonReason.ValueKind == System.Text.Json.JsonValueKind.String
                ? lessonReason.GetString()
            : null;
        int? expected = null;
        foreach (var name in new[] { "expectedVersion", "version", "expectedRevision" })
        {
            if (
                command.TryGetProperty(name, out var revisionProperty)
                && revisionProperty.ValueKind == System.Text.Json.JsonValueKind.Number
                && revisionProperty.TryGetInt32(out var value)
            )
            {
                expected = value;
                break;
            }
        }

        return (reason, expected);
    }

    private static T Replay<T>(SchedulingOperation saved, string fingerprint, SchedulingActor actor)
    {
        if (saved.Fingerprint != fingerprint || saved.ActorUserId != actor.UserId)
        {
            throw new ConflictException(FailureReasons.IdempotencyKeyReused);
        }

        if (saved.Status == OperationStatus.Rejected)
        {
            throw SchedulingErrors.FromStatus(saved.HttpStatus, saved.OutcomeCode!);
        }

        if (saved.Status != OperationStatus.Committed)
        {
            throw new OperationPendingException(FailureReasons.ReconciliationPending);
        }

        return Wire.Read<T>(saved.ResultJson);
    }
}
