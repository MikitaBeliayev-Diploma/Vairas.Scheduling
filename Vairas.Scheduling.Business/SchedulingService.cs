namespace Vairas.Scheduling.Business;

/// <summary>Transactional commands use trusted owner snapshots and one authoritative claim ledger.</summary>
public sealed partial class SchedulingService(
    IUnitOfWork unitOfWork,
    ILessonRepository lessonRepository,
    IAssessmentAppointmentRepository assessmentAppointmentRepository,
    IReservationClaimRepository reservationClaimRepository,
    ISchedulingOperationRepository schedulingOperationRepository,
    ISchedulingRequestRepository schedulingRequestRepository,
    ICandidateLessonRepository candidateLessonRepository,
    ISchedulingRuleVersionRepository schedulingRuleVersionRepository,
    IVehicleBlockRepository vehicleBlockRepository,
    ISchoolTransitionRepository schoolTransitionRepository,
    IOutboxMessageRepository outboxMessageRepository,
    IOwners owners,
    IReservationAuthority authority,
    TimeProvider clock,
    SchedulingOptions options
) : ISchedulingService
{
    // AC-018/AC-083/AC-099: the global learner conflict check across all schools is always on; no configuration disables it.
    private void Admission(SchedulingActor actor) => SchedulingRules.Fresh(actor, clock.GetUtcNow());

    private async Task<SchoolSnapshot> Authorize(
        CreateLessonRequest request,
        LessonKind kind,
        SchedulingActor actor,
        CancellationToken ct,
        bool requireVehicle = true,
        bool allocating = true
    )
    {
        Admission(actor);
        SchedulingRules.Shape(request, kind);
        // The free-text reason is Scheduling-owned; School receives only the exact resource/interval basis.
        var snapshot = await owners.SchoolAsync(request with { Reason = null }, actor, ct, allocating);
        SchedulingRules.Snapshot(snapshot, request, actor, clock.GetUtcNow());
        if (kind == LessonKind.Practical && requireVehicle)
        {
            var vehicle = await owners.VehicleAsync(request, ct);
            if (
                vehicle.VehicleId != request.VehicleId
                || vehicle.SchoolId != request.SchoolId
                || vehicle.TeacherId != request.TeacherId
                || vehicle.BranchId != request.BranchId
                || vehicle.Category != request.Category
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
        SchedulingRules.Fresh(actor, clock.GetUtcNow());
        return snapshot;
    }

    private async Task<SchoolSnapshot?> AdministratorAccess(Guid school, SchedulingActor actor, CancellationToken ct)
    {
        var access = await owners.AccessAsync(school, actor, ct);
        return
            access.Allowed
            && access.Administrator
            && access.SchoolId == school
            && access.ActingUserId == actor.UserId
            && access.SchoolRevision >= 1
            && access.ValidUntil > clock.GetUtcNow()
            ? access
            : null;
    }

    private async Task Barrier(SchoolSnapshot snapshot, CancellationToken ct)
    {
        var row = await schoolTransitionRepository.FindBarrierAsync(snapshot.SchoolId, ct);
        if (row is not null && (row.PendingOperationId is not null || row.RevisionFloor > snapshot.SchoolRevision))
        {
            throw new ServiceUnavailableException(FailureReasons.EligibilityReconciliationPending);
        }
    }

    private async Task<(bool Found, T? Value)> TrySaved<T>(
        Guid school,
        Guid operation,
        string action,
        Guid? target,
        object payload,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        Admission(actor);
        SchedulingRules.Id(school);
        SchedulingRules.Id(operation);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var saved = await schedulingOperationRepository.FindAsync(school, operation, ct);
        if (saved is null)
        {
            return (false, default);
        }

        var access = await owners.AccessAsync(school, actor, ct);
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
            "CompleteLesson" => access.TeacherMember,
            "CorrectActualInterval" => access.CanCorrect,
            "PublishRule" => access.Administrator && access.RuleOwner,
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

        if (saved.Status == OperationStatus.Committed && actor.Channel == "MCP" && saved.UserConfirmedAt is null)
        {
            throw new ServiceUnavailableException(FailureReasons.ConfirmationEvidenceUnavailable);
        }

        return (true, Replay<T>(saved, fingerprint, actor));
    }

    private async Task<T> Execute<T>(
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
        Admission(actor);
        SchedulingRules.Id(operation);
        var fingerprint = SchedulingRules.Fingerprint(action, school, target, payload, actor);
        var (reason, expected) = CommandMetadata(payload);
        DateTimeOffset? confirmedAt =
            actor.Channel == "MCP" ? await owners.ConfirmAsync(actor, operation, fingerprint, ct) : null;
        try
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(school, true, ct);
            SchedulingRules.Fresh(actor, clock.GetUtcNow());
            if (snapshot.ValidUntil <= clock.GetUtcNow())
            {
                throw new ServiceUnavailableException(FailureReasons.AuthorizationExpired);
            }

            await Barrier(snapshot, ct);
            var saved = await schedulingOperationRepository.FindAsync(operation, ct);
            if (saved is not null)
            {
                return Replay<T>(saved, fingerprint, actor);
            }

            if (actor.ConfirmedAction is not null)
            {
                await VerifyConfirmedBasis(actor.ConfirmedAction, actor, ct);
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
                TargetLessonId = action is "Reschedule" or "Cancel" or "CompleteLesson" or "CorrectActualInterval"
                    ? target
                    : null,
                ExpectedLessonRevision = action
                    is "Reschedule"
                        or "Cancel"
                        or "CompleteLesson"
                        or "CorrectActualInterval"
                    ? expected
                    : null,
                TargetAppointmentId = action == "CancelAssessment" ? target : null,
                RequestId = action is "SubmitRequest" or "GenerateProposal" or "ConfirmSchedule" or "ReviseDraft"
                    ? target
                    : null,
                RequestRevision = action is "SubmitRequest" or "GenerateProposal" or "ConfirmSchedule" or "ReviseDraft"
                    ? expected
                    : null,
            };
            schedulingOperationRepository.Add(op);
            await transaction.SaveChangesAsync(ct);
            var result = await work(transaction, now);
            if (result is LessonResponse lessonResult)
            {
                op.ResultLessonId = lessonResult.LessonId;
            }

            if (result is AssessmentResponse appointmentResult)
            {
                op.ResultAppointmentId = appointmentResult.AppointmentId;
            }

            op.ResultJson = Wire.Save(result);
            op.Status = OperationStatus.Committed;
            op.FinishedAt = clock.GetUtcNow();
            op.OutcomeCode = "COMMITTED";
            op.HttpStatus = action is "CreateLesson" or "CreateAssessment" or "CreateDraft" or "PublishRule"
                ? 201
                : 200;
            SchedulingRules.Fresh(actor, clock.GetUtcNow());
            if (snapshot.ValidUntil <= clock.GetUtcNow())
            {
                throw new ServiceUnavailableException(FailureReasons.AuthorizationExpired);
            }

            if (actor.ConfirmedAction is not null)
            {
                await owners.ConfirmAsync(actor, operation, fingerprint, ct);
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

    /// <summary>
    /// A command that runs inside its writing transaction reads through it; anything else reads in a transaction of
    /// its own. Only one transaction is open at a time.
    /// </summary>
    private async Task<IUnitOfWorkTransaction?> ReadingTransaction(
        Guid school,
        bool insideTransaction,
        CancellationToken ct
    ) => insideTransaction ? null : await unitOfWork.BeginTransactionAsync(school, false, ct);

    private async Task<Lesson> Read(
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
            Admission(actor);
            var access = await owners.AccessAsync(school, actor, ct);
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
        await using var transaction = await ReadingTransaction(school, insideTransaction, ct);
        return await lessonRepository.FindAsync(school, id, ct) ?? throw new NotFoundException(FailureReasons.NotFound);
    }

    /// <param name="reserving">False when a past physical interval is recorded: a vehicle blocked after the lesson took place does not undo the fact.</param>
    private async Task Evaluate(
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
        if (!result.CanCommit && result.Problems.Any(x => x.Code.Contains("UNVERIFIED", StringComparison.Ordinal)))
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
        foreach (var rule in ReservationClaimFactory.Evidence(operation, result.AppliedRules ?? []))
        {
            schedulingOperationRepository.AddRule(rule);
        }
    }

    private void Event(
        Lesson lesson,
        string type,
        DateTimeOffset now,
        DateTimeOffset? previousStart = null,
        DateTimeOffset? previousEnd = null
    ) => outboxMessageRepository.Add(SchedulingEvents.Create(lesson, type, now, previousStart, previousEnd));

    private static Lesson Build(
        CreateLessonRequest r,
        LessonKind kind,
        SchoolSnapshot snapshot,
        DateTimeOffset now,
        Guid? candidate = null
    ) =>
        new()
        {
            Id = Guid.NewGuid(),
            SchoolId = r.SchoolId,
            Kind = kind,
            BranchId = r.BranchId,
            TeacherId = r.TeacherId,
            CategoryCode = r.Category,
            StartsAt = r.StartsAt,
            EndsAt = r.EndsAt,
            StudentId = r.StudentId,
            EnrollmentId = r.EnrollmentId,
            VehicleId = r.VehicleId,
            GroupId = r.GroupId,
            GroupMembershipRevision = snapshot.MembershipRevision,
            Revision = 1,
            Status = LessonStatus.Scheduled,
            CreatedAt = now,
            SourceCandidateId = candidate,
        };

    private static Guid[] Students(Lesson lesson, SchoolSnapshot snapshot) =>
        lesson.Kind == LessonKind.Practical
            ? [lesson.StudentId!.Value]
            : snapshot.Participants.Select(x => x.StudentId).ToArray();

    private void AddLesson(Lesson lesson, SchoolSnapshot snapshot, Guid operation, DateTimeOffset now)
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

        foreach (var claim in ReservationClaimFactory.ForLesson(lesson, participants, operation, now))
        {
            reservationClaimRepository.Add(claim);
        }

        Event(lesson, "LessonScheduled", now);
    }

    public async Task<LessonResponse> CreateAsync(
        CreateLessonRequest request,
        LessonKind kind,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        request = SchedulingRules.LessonReason(request, kind);
        var prior = await TrySaved<LessonResponse>(
            request.SchoolId,
            operation,
            "CreateLesson",
            null,
            new { request, kind },
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var snapshot = await Authorize(request, kind, actor, ct);
        if (!snapshot.Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        await RequireOutstandingRequirement(request, kind, actor, snapshot, ct);
        return await Execute(
            request.SchoolId,
            operation,
            "CreateLesson",
            null,
            new { request, kind },
            actor,
            snapshot,
            async (transaction, now) =>
            {
                var lesson = Build(request, kind, snapshot, now);
                lesson.Reason = request.Reason;
                await Evaluate(
                    request.SchoolId,
                    [SchedulingRules.Session(lesson, Students(lesson, snapshot))],
                    [],
                    operation,
                    ct
                );
                AddLesson(lesson, snapshot, operation, now);
                return SchedulingRules.LessonDto(lesson);
            },
            ct
        );
    }

    /// <summary>
    /// US-010 / AC-024–025: a practical lesson that states an additional-training reason must address a requirement Learning Tracking
    /// still reports as outstanding for that exact enrollment; the free-text reason alone is not proof of applicability.
    /// </summary>
    private async Task RequireOutstandingRequirement(
        CreateLessonRequest request,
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
            var evidence = await owners.RequirementAsync(request.SchoolId, enrollment, kind, actor, ct);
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

    /// <summary>AC-021: the retained history of a lesson, readable by whoever may read the lesson itself.</summary>
    public async Task<IReadOnlyList<LessonChangeResponse>> ChangesAsync(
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
            .Select(x => new LessonChangeResponse(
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

    public async Task<LessonResponse> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct)
    {
        var lesson = await Read(school, id, ct, actor);
        // Administrators read under school authority, so a booking whose participant later lost eligibility stays visible.
        SchoolSnapshot snapshot;
        // AC-045: a lesson the caller is not part of is not disclosed, not even as "forbidden".
        try
        {
            snapshot = await AdministratorAccess(school, actor, ct)
                ?? await Authorize(SchedulingRules.Input(lesson), lesson.Kind, actor, ct, false, false);
        }
        catch (ForbiddenException)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await Barrier(snapshot, ct);
        return SchedulingRules.LessonDto(lesson);
    }

    public async Task<LessonResponse> RescheduleAsync(
        Guid school,
        Guid id,
        RescheduleLessonRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await TrySaved<LessonResponse>(school, operation, "Reschedule", id, request, actor, ct);
        if (prior.Found)
        {
            return prior.Value!;
        }

        SchedulingRules.Revision(request.ExpectedVersion);
        SchedulingRules.Reason(request.Reason);
        var old = await Read(school, id, ct, actor);
        var input = SchedulingRules.Input(old) with { StartsAt = request.StartsAt, EndsAt = request.EndsAt };
        var snapshot = await Authorize(input, old.Kind, actor, ct);
        if (!snapshot.Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        return await Execute(
            school,
            operation,
            "Reschedule",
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

                var changed = Build(input, lesson.Kind, snapshot, now);
                changed.Id = id;
                await Evaluate(
                    school,
                    [SchedulingRules.Session(changed, Students(changed, snapshot))],
                    [id],
                    operation,
                    ct
                );
                lessonRepository.AddChange(
                    LessonRevisionPolicy.BeginMaterialChange(lesson, request.ExpectedVersion, operation, now)
                );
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

                foreach (var claim in ReservationClaimFactory.ForLesson(lesson, participants, operation, now))
                {
                    reservationClaimRepository.Add(claim);
                }

                Event(lesson, "LessonRescheduled", now, old.StartsAt, old.EndsAt);
                return SchedulingRules.LessonDto(lesson);
            },
            ct
        );
    }

    public async Task<LessonResponse> CancelAsync(
        Guid school,
        Guid id,
        CancelLessonRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await TrySaved<LessonResponse>(school, operation, "Cancel", id, request, actor, ct);
        if (prior.Found)
        {
            return prior.Value!;
        }

        SchedulingRules.Reason(request.Reason);
        SchedulingRules.Revision(request.ExpectedVersion);
        // Releasing a booking needs only school administrator authority, never the participants' current eligibility:
        // otherwise a lesson of a deactivated student or teacher could never be cancelled.
        var old = await Read(school, id, ct, actor);
        var snapshot = await AdministratorAccess(school, actor, ct)
            ?? throw new ForbiddenException(FailureReasons.AccessDenied);
        return await Execute(
            school,
            operation,
            "Cancel",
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

                lessonRepository.AddChange(
                    LessonRevisionPolicy.BeginMaterialChange(row, request.ExpectedVersion, operation, now)
                );
                row.Status = LessonStatus.Cancelled;
                foreach (var claim in await reservationClaimRepository.ListActiveOfLessonAsync(id, ct))
                {
                    claim.Status = ReservationStatus.Released;
                    claim.ReleasedAt = SchedulingRules.NotBefore(now, claim.CreatedAt);
                }
                Event(row, "LessonCancelled", now);
                return SchedulingRules.LessonDto(row);
            },
            ct
        );
    }

    public async Task<LessonResponse> CompleteAsync(
        Guid school,
        Guid id,
        CompleteLessonRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    ) =>
        await Actual(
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

    public async Task<LessonResponse> CorrectAsync(
        Guid school,
        Guid id,
        CorrectIntervalRequest request,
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

    private async Task<LessonResponse> Actual(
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
        var prior = await TrySaved<LessonResponse>(
            school,
            operation,
            reason is null ? "CompleteLesson" : "CorrectActualInterval",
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

        var old = await Read(school, id, ct, actor);
        var snapshot = await Authorize(SchedulingRules.Input(old), old.Kind, actor, ct, false, false);
        if (reason is null ? actor.TeacherId != old.TeacherId : !snapshot.CanCorrect)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        var factualInput = SchedulingRules.Input(old) with { StartsAt = from, EndsAt = to };
        var factualSnapshot = await owners.SchoolAsync(factualInput, actor, ct, false);
        SchedulingRules.Snapshot(factualSnapshot, factualInput, actor, clock.GetUtcNow());
        if (
            factualSnapshot.SchoolRevision != snapshot.SchoolRevision
            || factualSnapshot.MembershipRevision != snapshot.MembershipRevision
        )
        {
            throw new ConflictException(FailureReasons.SourceStale);
        }

        return await Execute(
            school,
            operation,
            reason is null ? "CompleteLesson" : "CorrectActualInterval",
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
                    return SchedulingRules.LessonDto(row);
                }
                // Evaluate physical interval separately without replacing the original planned reservation ledger.
                var check = Build(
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
                await Evaluate(
                    school,
                    [SchedulingRules.Session(check, Students(check, snapshot))],
                    [id],
                    operation,
                    ct,
                    false
                );
                lessonRepository.AddChange(LessonRevisionPolicy.BeginMaterialChange(row, version, operation, now));
                row.Status = LessonStatus.Completed;
                row.ActualStart = from;
                row.ActualEnd = to;
                Event(row, "LessonCompleted", now);
                return SchedulingRules.LessonDto(row);
            },
            ct
        );
    }

    public async Task<TrainingSourceResponse> TrainingSourceAsync(Guid school, Guid id, CancellationToken ct)
    {
        var x = await Read(school, id, ct);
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

    public async Task<OperationResponse> OperationAsync(
        Guid school,
        Guid id,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        Admission(actor);
        var access = await owners.AccessAsync(school, actor, ct);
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
}
