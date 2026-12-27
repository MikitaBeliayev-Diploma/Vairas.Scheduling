namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// Scheduling requests: the draft with its inputs, the submission, the generated proposal and its confirmation.
/// </summary>
public sealed class SchedulingRequestService(
    IUnitOfWork unitOfWork,
    ISchedulingOperationRepository schedulingOperationRepository,
    ISchedulingRequestRepository schedulingRequestRepository,
    ICandidateLessonRepository candidateLessonRepository,
    ISchedulingRuleVersionRepository schedulingRuleVersionRepository,
    ISchedulingAccessService accessService,
    ILessonPlacementService placementService,
    ISchedulingOperationService operationService,
    ISchoolManagementClient schoolManagementClient,
    IVehicleManagementClient vehicleManagementClient,
    ILearningTrackingClient learningTrackingClient,
    IReservationAuthority authority,
    TimeProvider clock,
    SchedulingOptions options
) : ISchedulingRequestService
{
    public async Task<SchedulingRequestDto> DraftAsync(
        Guid? id,
        SchedulingRequestInputs request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        request = request with { Issues = null };
        var prior = await operationService.FindRecordedAsync<SchedulingRequestDto>(
            request.SchoolId,
            operation,
            id is null ? OperationActions.CreateDraft : OperationActions.ReviseDraft,
            id,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var access = await accessService.RequireAdministratorAsync(request.SchoolId, actor, ct);
        if (
            (request.Windows?.Length ?? 0) > 1000
            || (request.Recurrences?.Any(x => x is null) ?? false)
            || new[]
            {
                request.EnrollmentIds,
                request.GroupIds,
                request.TeacherIds,
                request.VehicleIds,
                request.RuleVersionIds,
            }.Any(ids =>
                ids is not null
                && (ids.Length > 1000 || ids.Any(x => x == Guid.Empty) || ids.Distinct().Count() != ids.Length)
            )
        )
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }
        // AC-084: a planning period longer than allowed is a problem of the draft, kept with it; the submission refuses it.
        var early = new List<string>();
        if (TooLong(request))
        {
            early.Add(PlanningIssues.HorizonExceeded);
        }
        // AC-010: a foreign or unknown enrollment, group, teacher, vehicle or rule is denied when the draft is saved, not later.
        // An own teacher who cannot be planned now (AC-009) is named instead.
        early.AddRange(await schoolManagementClient.ConfirmDraftReferencesAsync(request, actor, ct));
        foreach (var vehicle in (request.VehicleIds ?? []).Distinct())
        {
            await vehicleManagementClient.RequireOwnershipAsync(request.SchoolId, vehicle, ct);
        }

        if (request.RuleVersionIds is { Length: > 0 } named)
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(request.SchoolId, false, ct);
            var known = (await schedulingRuleVersionRepository.ListApplicableAsync(request.SchoolId, ct))
                .Select(x => x.Id)
                .ToHashSet();
            if (named.Any(x => !known.Contains(x)))
            {
                throw new ForbiddenException(FailureReasons.AccessDenied);
            }
        }
        var reversed = request.PlanningStart is DateOnly from && request.PlanningEnd is DateOnly to && to < from;
        // R.33: every problem the owners name is kept together: references and period from School and Scheduling, the
        // programme check of Learning Tracking and the vehicle checks of Vehicle Management.
        var all = early.Concat(await DraftIssues(request, actor, ct) ?? []).Distinct().ToArray();
        var stored = request with { Issues = all.Length > 0 ? all : null };
        return await operationService.RunAsync(
            request.SchoolId,
            operation,
            id is null ? OperationActions.CreateDraft : OperationActions.ReviseDraft,
            id,
            request,
            actor,
            access,
            async (transaction, now) =>
            {
                SchedulingRequest? previous = id is Guid key ? await Latest(request.SchoolId, key, ct) : null;
                if (previous is not null)
                {
                    if (request.ExpectedRevision != previous.Revision)
                    {
                        throw new ConflictException(FailureReasons.RevisionConflict);
                    }

                    if (previous.Status == RequestStatus.Confirmed)
                    {
                        throw new ConflictException(FailureReasons.RequestConfirmed);
                    }

                    if (previous.Status == RequestStatus.Ready)
                    {
                        previous.Status = RequestStatus.Stale;
                    }
                    else if (previous.Status == RequestStatus.Submitted)
                    {
                        previous.Status = RequestStatus.Superseded;
                    }
                }
                var row = new SchedulingRequest
                {
                    Id = id ?? Guid.NewGuid(),
                    Revision = (previous?.Revision ?? 0) + 1,
                    SchoolId = request.SchoolId,
                    Status = RequestStatus.Draft,
                    InputsJson = Wire.Save(stored),
                    BasisJson = "",
                    PlanningStart = reversed ? null : request.PlanningStart,
                    PlanningEnd = reversed ? null : request.PlanningEnd,
                    CreatedAt = now,
                    CreatedByUserId = actor.UserId,
                    SchoolRevision = access.SchoolRevision,
                };
                schedulingRequestRepository.Add(row);
                foreach (var enrollment in request.EnrollmentIds ?? [])
                {
                    schedulingRequestRepository.AddEnrollment(
                        new SchedulingRequestEnrollment
                        {
                            RequestId = row.Id,
                            RequestRevision = row.Revision,
                            EnrollmentId = enrollment,
                        }
                    );
                }

                foreach (var group in request.GroupIds ?? [])
                {
                    schedulingRequestRepository.AddGroup(
                        new SchedulingRequestGroup
                        {
                            RequestId = row.Id,
                            RequestRevision = row.Revision,
                            GroupId = group,
                        }
                    );
                }

                foreach (var window in (request.Windows ?? []).Where(w => w is not null && w.StartsAt < w.EndsAt))
                {
                    schedulingRequestRepository.AddWindow(
                        new SchedulingRequestWindow
                        {
                            Id = Guid.NewGuid(),
                            RequestId = row.Id,
                            RequestRevision = row.Revision,
                            StartsAt = window.StartsAt,
                            EndsAt = window.EndsAt,
                        }
                    );
                }

                foreach (
                    var item in (request.TeacherIds ?? [])
                        .Select(x => (Kind: ResourceKinds.Instructor, Id: x))
                        .Concat((request.VehicleIds ?? []).Select(x => (Kind: ResourceKinds.Vehicle, Id: x)))
                        .Distinct()
                )
                {
                    schedulingRequestRepository.AddResource(
                        new SchedulingRequestResource
                        {
                            RequestId = row.Id,
                            RequestRevision = row.Revision,
                            ResourceKind = item.Kind,
                            ResourceId = item.Id,
                        }
                    );
                }

                return RequestDto(row);
            },
            ct
        );
    }

    public async Task<SchedulingRequestInputs> GetInputsAsync(
        Guid school,
        Guid id,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await accessService.RequireNoBarrierAsync(access, ct);
        return Wire.Read<SchedulingRequestInputs>((await Latest(school, id, ct)).InputsJson);
    }

    public async Task<SchedulingRequestPageDto> ListAsync(
        Guid school,
        int offset,
        int limit,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        if (offset < 0 || limit is < 1 or > 100)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await accessService.RequireNoBarrierAsync(access, ct);
        var groups = (await schedulingRequestRepository.ListAsync(school, ct))
            .GroupBy(x => x.Id)
            .Select(g => new { Row = g.OrderByDescending(x => x.Revision).First(), Created = g.Min(x => x.CreatedAt) })
            .OrderByDescending(x => x.Row.CreatedAt)
            .ThenBy(x => x.Row.Id)
            .Skip(offset)
            .Take(limit + 1)
            .ToArray();
        return new(
            groups
                .Take(limit)
                .Select(x => new SchedulingRequestListItemDto(
                    RequestDto(x.Row),
                    Wire.Read<SchedulingRequestInputs>(x.Row.InputsJson),
                    x.Created,
                    x.Row.CreatedAt,
                    x.Row.GeneratedAt is not null
                ))
                .ToArray(),
            groups.Length > limit ? offset + limit : null
        );
    }

    public async Task<SchedulingRequestDto> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct)
    {
        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await accessService.RequireNoBarrierAsync(access, ct);
        return RequestDto(await Latest(school, id, ct));
    }

    public async Task<SchedulingRequestDto> SubmitAsync(
        Guid school,
        Guid id,
        RequestRevisionCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<SchedulingRequestDto>(
            school,
            operation,
            OperationActions.SubmitRequest,
            id,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        var (_, inputs) = await PlanningRead(school, id, request.ExpectedRevision, ct);
        var basis = await ResolvePlan(inputs, actor, ct);
        return await operationService.RunAsync(
            school,
            operation,
            OperationActions.SubmitRequest,
            id,
            request,
            actor,
            access,
            async (transaction, now) =>
            {
                var row = await Latest(school, id, ct);
                if (row.Revision != request.ExpectedRevision || row.Status != RequestStatus.Draft)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                foreach (var snapshot in basis.Snapshots)
                {
                    await accessService.RequireNoBarrierAsync(snapshot, ct);
                }

                var rules = (await schedulingRuleVersionRepository.ListApplicableAsync(school, ct))
                    .Select(SchedulingRules.Rule)
                    .ToArray();
                // Verify mandatory rule coverage without treating mutually exclusive placement options as one schedule.
                var ruleIds = rules.Select(x => x.Id).ToHashSet();
                var appliedRuleIds = new HashSet<Guid>();
                foreach (var (demand, option) in basis.Plan.Demands.SelectMany(d => d.Options.Select(o => (d, o))))
                {
                    var index =
                        basis.Plan.Demands.TakeWhile(d => d != demand).Sum(d => d.Options.Length)
                        + Array.IndexOf(demand.Options, option);
                    var lesson = LessonMappings.ToLesson(option, demand.Kind, basis.Snapshots[index], now);
                    var result = new SchedulingRuleEngine().Evaluate(
                        new(
                            school,
                            [
                                SchedulingRules.Session(
                                    lesson,
                                    LessonMappings.StudentIds(lesson, basis.Snapshots[index])
                                ),
                            ],
                            rules,
                            true,
                            true,
                            true
                        )
                    );
                    if (
                        result.Problems.Any(x =>
                            x.Code
                                is RuleProblemCodes.UnverifiedMandatoryRule
                                    or RuleProblemCodes.UnsupportedRule
                                    or RuleProblemCodes.InvalidRule
                        )
                    )
                    {
                        throw new ServiceUnavailableException(FailureReasons.RuleVerificationRequired);
                    }

                    foreach (var rule in result.AppliedRules ?? [])
                    {
                        appliedRuleIds.Add(rule.Id);
                    }
                }
                if (inputs.RuleVersionIds is not null && inputs.RuleVersionIds.Any(x => !ruleIds.Contains(x)))
                {
                    throw new ConflictException(FailureReasons.RuleVersionStale);
                }

                foreach (var rule in appliedRuleIds)
                {
                    schedulingRequestRepository.AddRule(
                        new SchedulingRequestRule
                        {
                            RequestId = id,
                            RequestRevision = row.Revision,
                            RuleVersionId = rule,
                        }
                    );
                }

                row.BasisJson = Wire.Save(basis with { CatalogueRuleIds = ruleIds.Order().ToArray() });
                row.SchoolRevision = access.SchoolRevision;
                row.Status = RequestStatus.Submitted;
                row.SubmittedAt = now;
                row.SubmittedByUserId = actor.UserId;
                foreach (var enrollment in await schedulingRequestRepository.ListEnrollmentsAsync(id, row.Revision, ct))
                {
                    var sample = basis.Snapshots.FirstOrDefault(x => x.EnrollmentId == enrollment.EnrollmentId);
                    enrollment.StudentId = sample?.StudentId;
                    enrollment.EnrollmentRevision = sample?.SchoolRevision;
                    enrollment.TrainingProgramVersionId = inputs.ProgramVersionId;
                    enrollment.CategoryCode = sample?.Category;
                }
                foreach (var group in await schedulingRequestRepository.ListGroupsAsync(id, row.Revision, ct))
                {
                    var sample = basis.Snapshots.FirstOrDefault(x => x.GroupId == group.GroupId);
                    group.MembershipRevision = sample?.MembershipRevision;
                    group.TrainingProgramVersionId = inputs.ProgramVersionId;
                    group.CategoryCode = sample?.Category;
                }
                return RequestDto(row);
            },
            ct
        );
    }

    public async Task<ScheduleProposalDto> GenerateAsync(
        Guid school,
        Guid id,
        RequestRevisionCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<ScheduleProposalDto>(
            school,
            operation,
            OperationActions.GenerateProposal,
            id,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        var (source, inputs) = await PlanningRead(school, id, request.ExpectedRevision, ct);
        // AC-088: a saved draft has no frozen basis; a proposal is generated only from a submitted snapshot.
        if (source.Status == RequestStatus.Draft || string.IsNullOrEmpty(source.BasisJson))
        {
            throw new ConflictException(FailureReasons.RequestNotSubmitted);
        }
        // AC-088: an out-of-date request and a request that already has its proposal are told apart from an unsubmitted one.
        if (source.Status == RequestStatus.Confirmed)
        {
            throw new ConflictException(FailureReasons.RequestConfirmed);
        }

        if (source.Status is RequestStatus.Stale or RequestStatus.Superseded)
        {
            throw new ConflictException(FailureReasons.RequestStale);
        }

        if (source.Status is RequestStatus.Ready or RequestStatus.Infeasible)
        {
            throw new ConflictException(FailureReasons.ProposalAlreadyGenerated);
        }

        var frozen = Wire.Read<PlanningBasis>(source.BasisJson);
        var current = await ResolvePlan(inputs, actor, ct);
        if (frozen.Plan.Version != current.Plan.Version || source.SchoolRevision != access.SchoolRevision)
        {
            throw new ConflictException(FailureReasons.SourceStale);
        }

        IReadOnlyList<RuleVersion> rules;
        await using (var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            await accessService.RequireNoBarrierAsync(access, ct);
            rules = (await schedulingRuleVersionRepository.ListApplicableAsync(school, ct))
                .Select(SchedulingRules.Rule)
                .ToArray();
        }
        if (!rules.Select(x => x.Id).Order().SequenceEqual(frozen.CatalogueRuleIds.Order()))
        {
            throw new ConflictException(FailureReasons.RuleVersionStale);
        }

        var allOptions = current
            .Plan.Demands.SelectMany(d =>
                d.Options.Select(o =>
                    SchedulingRules.Session(
                        LessonMappings.ToLesson(
                            o,
                            d.Kind,
                            current.Snapshots[
                                Array.IndexOf(current.Plan.Demands.SelectMany(x => x.Options).ToArray(), o)
                            ],
                            clock.GetUtcNow()
                        ),
                        d.Kind == LessonKind.Practical
                            ? [o.StudentId!.Value]
                            : current
                                .Snapshots[Array.IndexOf(current.Plan.Demands.SelectMany(x => x.Options).ToArray(), o)]
                                .Participants.Select(x => x.StudentId)
                                .ToArray()
                    )
                )
            )
            .ToArray();
        var range = SchedulingRules.AccountingWindow(allOptions, rules);
        var existing = await authority.ReadAsync(
            school,
            allOptions.SelectMany(x => x.StudentIds).Distinct().ToArray(),
            range.From,
            range.To,
            ct,
            allOptions.Select(x => x.TeacherId).Distinct().ToArray(),
            allOptions.Where(x => x.VehicleId.HasValue).Select(x => x.VehicleId!.Value).Distinct().ToArray()
        );
        var selected = ScheduleGenerator.Generate(
            current.Plan,
            allOptions,
            existing,
            rules,
            school,
            inputs.Recurrences ?? [],
            options,
            ct
        );
        var unmetPreferences = selected is null
            ? []
            : ScheduleGenerator.UnmetPreferences(selected, allOptions, existing, rules, school);
        string[] infeasible = selected is null
            ?
            [
                PlanningIssues.HardConstraintsUnsatisfied,
                .. ScheduleGenerator.InfeasibilityReasons(current.Plan, allOptions, existing, rules, school),
            ]
            : [];
        return await operationService.RunAsync(
            school,
            operation,
            OperationActions.GenerateProposal,
            id,
            request,
            actor,
            access,
            async (transaction, now) =>
            {
                var row = await Latest(school, id, ct);
                if (
                    row.Revision != request.ExpectedRevision
                    || row.Status != RequestStatus.Submitted
                    || row.SchoolRevision != access.SchoolRevision
                )
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                var localRules = await schedulingRuleVersionRepository.ListApplicableAsync(school, ct);
                if (!localRules.Select(x => x.Id).Order().SequenceEqual(frozen.CatalogueRuleIds.Order()))
                {
                    throw new ConflictException(FailureReasons.RuleVersionStale);
                }

                row.GeneratedAt = now;
                row.Status = selected is null ? RequestStatus.Infeasible : RequestStatus.Ready;
                var practical = new List<CreateLessonCommand>();
                var theory = new List<CreateLessonCommand>();
                var series = new Dictionary<Guid, Guid>();
                foreach (var recurrence in inputs.Recurrences ?? [])
                {
                    var demand = current.Plan.Demands.SingleOrDefault(x => x.DemandId == recurrence.DemandId)
                        ?? throw new BadRequestException(FailureReasons.UnknownRecurrenceDemand);
                    var idSeries = Guid.NewGuid();
                    series.Add(demand.DemandId, idSeries);
                    candidateLessonRepository.AddSeries(
                        new RecurringLessonSeries
                        {
                            Id = idSeries,
                            SchoolId = school,
                            Kind = demand.Kind,
                            Frequency = recurrence.Frequency,
                            RecurrenceInterval = recurrence.Interval,
                            Weekdays = recurrence.Weekdays.Select(x => (short)x).ToArray(),
                            LocalStartTime = recurrence.LocalStartTime,
                            DurationMinutes = demand.DurationMinutes,
                            TimeZone = SchedulingRuleEngine.TimeZoneId,
                            StartsOn = recurrence.StartsOn,
                            EndsOn = recurrence.EndsOn,
                            OccurrenceCount = recurrence.OccurrenceCount,
                        }
                    );
                }
                foreach (var index in selected ?? [])
                {
                    var template = current
                        .Plan.Demands.SelectMany(d => d.Options.Select(o => (Input: o, Kind: d.Kind)))
                        .ElementAt(index);
                    var snapshot = current.Snapshots[index];
                    await accessService.RequireNoBarrierAsync(snapshot, ct);
                    var demandId = current.Plan.Demands.First(d => d.Options.Contains(template.Input)).DemandId;
                    var candidate = new CandidateLesson
                    {
                        Id = Guid.NewGuid(),
                        RequestId = id,
                        RequestRevision = row.Revision,
                        Kind = template.Kind,
                        StudentId = template.Input.StudentId,
                        EnrollmentId = template.Input.EnrollmentId,
                        GroupId = template.Input.GroupId,
                        TeacherId = template.Input.TeacherId,
                        VehicleId = template.Input.VehicleId,
                        BranchId = template.Input.BranchId,
                        StartsAt = template.Input.StartsAt,
                        EndsAt = template.Input.EndsAt,
                        CategoryCode = template.Input.Category,
                        SeriesId =
                            series.GetValueOrDefault(demandId) is var sourceSeries && sourceSeries != Guid.Empty
                                ? sourceSeries
                                : null,
                    };
                    candidateLessonRepository.Add(candidate);
                    if (template.Kind == LessonKind.Theory)
                    {
                        foreach (var p in snapshot.Participants)
                        {
                            candidateLessonRepository.AddParticipant(
                                new CandidateLessonParticipant
                                {
                                    CandidateLessonId = candidate.Id,
                                    EnrollmentId = p.EnrollmentId,
                                    StudentId = p.StudentId,
                                    MembershipRevision = snapshot.MembershipRevision!.Value,
                                }
                            );
                        }
                    }
                    (template.Kind == LessonKind.Practical ? practical : theory).Add(template.Input);
                }
                return new ScheduleProposalDto(
                    id,
                    row.Revision,
                    row.Status,
                    practical,
                    theory,
                    infeasible,
                    unmetPreferences
                );
            },
            ct
        );
    }

    public async Task<ScheduleProposalDto> GetProposalAsync(
        Guid school,
        Guid id,
        int revision,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        SchedulingRules.Revision(revision);
        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        await accessService.RequireNoBarrierAsync(access, ct);
        var row = await schedulingRequestRepository.FindAsync(school, id, revision, ct)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        if (row.GeneratedAt is null)
        {
            throw new NotFoundException(FailureReasons.NotFound);
        }

        var candidates = await candidateLessonRepository.ListAsync(id, revision, ct);
        // The reasons of an infeasible outcome were established when the proposal was generated; they are read back from the
        // result kept with that operation, so a later read says the same as the generation did.
        IReadOnlyList<string> issues = [];
        if (row.Status == RequestStatus.Infeasible)
        {
            var generated = (
                await schedulingOperationRepository.ListCommittedOfRequestAsync(
                    school,
                    id,
                    OperationActions.GenerateProposal,
                    ct
                )
            )
                .OrderByDescending(x => x.FinishedAt)
                .FirstOrDefault(x => x.ResultJson.Length > 0);
            var kept = generated is null ? null : Wire.Read<ScheduleProposalDto>(generated.ResultJson);
            issues =
                kept is { Revision: var r, Issues.Count: > 0 } && r == revision
                    ? kept.Issues
                    : [PlanningIssues.HardConstraintsUnsatisfied];
        }
        CreateLessonCommand Dto(CandidateLesson x)
        {
            return new(
                school,
                x.BranchId,
                x.TeacherId,
                x.CategoryCode,
                x.StartsAt,
                x.EndsAt,
                x.EnrollmentId,
                x.StudentId,
                x.VehicleId,
                x.GroupId
            );
        }

        return new(
            id,
            revision,
            row.Status,
            candidates.Where(x => x.Kind == LessonKind.Practical).OrderBy(x => x.StartsAt).Select(Dto).ToArray(),
            candidates.Where(x => x.Kind == LessonKind.Theory).OrderBy(x => x.StartsAt).Select(Dto).ToArray(),
            issues
        );
    }

    public async Task<SchedulingOperationDto> ConfirmAsync(
        Guid school,
        Guid id,
        RequestRevisionCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<SchedulingOperationDto>(
            school,
            operation,
            OperationActions.ConfirmSchedule,
            id,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var access = await accessService.RequireAdministratorAsync(school, actor, ct);
        var (source, inputs) = await PlanningRead(school, id, request.ExpectedRevision, ct);
        if (source.Status == RequestStatus.Draft || string.IsNullOrEmpty(source.BasisJson))
        {
            throw new ConflictException(FailureReasons.RequestNotSubmitted);
        }

        if (source.Status is RequestStatus.Stale or RequestStatus.Superseded)
        {
            throw new ConflictException(FailureReasons.RequestStale);
        }

        var frozen = Wire.Read<PlanningBasis>(source.BasisJson);
        var plan = await learningTrackingClient.PlanAsync(inputs, actor, ct);
        if (
            plan.Version != frozen.Plan.Version
            || !plan.Complete
            || plan.SchoolId != school
            || plan.ProgramVersionId != inputs.ProgramVersionId
        )
        {
            throw new ConflictException(FailureReasons.SourceStale);
        }

        CandidateLesson[] candidates;
        await using (var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct))
        {
            candidates = (await candidateLessonRepository.ListAsync(id, request.ExpectedRevision, ct))
                .OrderBy(x => x.Id)
                .ToArray();
        }

        var snapshots = new List<SchoolSnapshot>();
        foreach (var c in candidates)
        {
            snapshots.Add(
                await accessService.AuthorizeLessonAsync(
                    new(
                        school,
                        c.BranchId,
                        c.TeacherId,
                        c.CategoryCode,
                        c.StartsAt,
                        c.EndsAt,
                        c.EnrollmentId,
                        c.StudentId,
                        c.VehicleId,
                        c.GroupId
                    ),
                    c.Kind,
                    actor,
                    ct
                )
            );
        }

        return await operationService.RunAsync(
            school,
            operation,
            OperationActions.ConfirmSchedule,
            id,
            request,
            actor,
            access,
            async (transaction, now) =>
            {
                var row = await Latest(school, id, ct);
                if (
                    row.Revision != request.ExpectedRevision
                    || row.Status != RequestStatus.Ready
                    || row.SchoolRevision != access.SchoolRevision
                    || candidates.Length == 0
                )
                {
                    throw new ConflictException(FailureReasons.ProposalStale);
                }

                var rules = await schedulingRuleVersionRepository.ListApplicableAsync(school, ct);
                if (!rules.Select(x => x.Id).Order().SequenceEqual(frozen.CatalogueRuleIds.Order()))
                {
                    throw new ConflictException(FailureReasons.RuleVersionStale);
                }

                var lessons = new List<Lesson>();
                for (var i = 0; i < candidates.Length; i++)
                {
                    var c = candidates[i];
                    var snapshot = snapshots[i];
                    await accessService.RequireNoBarrierAsync(snapshot, ct);
                    if (snapshot.ValidUntil <= clock.GetUtcNow())
                    {
                        throw new ServiceUnavailableException(FailureReasons.AuthorizationExpired);
                    }

                    if (c.Kind == LessonKind.Theory)
                    {
                        var participants = await candidateLessonRepository.ListParticipantsAsync(c.Id, ct);
                        if (
                            participants.Any(x => x.MembershipRevision != snapshot.MembershipRevision)
                            || !participants
                                .Select(x => new Participant(x.EnrollmentId, x.StudentId))
                                .OrderBy(x => x.StudentId)
                                .SequenceEqual(snapshot.Participants.OrderBy(x => x.StudentId))
                        )
                        {
                            throw new ConflictException(FailureReasons.RosterChanged);
                        }
                    }
                    var lesson = LessonMappings.ToLesson(
                        new(
                            school,
                            c.BranchId,
                            c.TeacherId,
                            c.CategoryCode,
                            c.StartsAt,
                            c.EndsAt,
                            c.EnrollmentId,
                            c.StudentId,
                            c.VehicleId,
                            c.GroupId
                        ),
                        c.Kind,
                        snapshot,
                        now,
                        c.Id
                    );
                    lesson.SeriesId = c.SeriesId;
                    lessons.Add(lesson);
                }
                await placementService.EvaluateAsync(
                    school,
                    lessons
                        .Select((x, i) => SchedulingRules.Session(x, LessonMappings.StudentIds(x, snapshots[i])))
                        .ToArray(),
                    [],
                    operation,
                    ct
                );
                for (var i = 0; i < lessons.Count; i++)
                {
                    placementService.Add(lessons[i], snapshots[i], operation, now);
                }
                // Flush the operation and lessons before introducing the confirmed-request FK cycle.
                await transaction.SaveChangesAsync(ct);
                row.Status = RequestStatus.Confirmed;
                row.ConfirmedAt = now;
                row.ConfirmedOperationId = operation;
                return new SchedulingOperationDto(
                    operation,
                    OperationStatus.Committed,
                    lessons.Select(x => x.Id).ToArray(),
                    OutcomeCodes.Committed
                );
            },
            ct
        );
    }

    /// <summary>
    /// AC-007 / AC-009: a draft that has every input is checked against the owners the way a submission would be, and what
    /// they refuse is kept with the draft as a named problem: a category that does not match the programme, a learner on
    /// another programme version, a group nobody can be planned for. The draft is saved either way and stays unsubmitted.
    /// </summary>
    private async Task<string[]?> DraftIssues(
        SchedulingRequestInputs draft,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        if (Missing(draft).Length > 0)
        {
            return null;
        }

        try
        {
            var plan = await learningTrackingClient.PlanAsync(draft, actor, ct);
            if (!plan.Complete || plan.ProgramVersionId != draft.ProgramVersionId)
            {
                return [PlanningIssues.InputsIncomplete];
            }
            // AC-009: an ineligible vehicle (category, instructor assignment, status) is named at draft time, as the
            // submission would refuse it. Each vehicle/instructor/branch/category combination is asked once.
            var now = clock.GetUtcNow();
            var issues = new List<string>();
            foreach (
                var option in (plan.Demands ?? [])
                    .Where(d => d?.Kind == LessonKind.Practical)
                    .SelectMany(d => d.Options ?? [])
                    .Where(o => o?.VehicleId is not null)
                    .DistinctBy(o => (o.VehicleId, o.TeacherId, o.BranchId, o.Category))
                    .Take(50)
            )
            {
                VehicleSnapshot vehicle;
                try
                {
                    vehicle = await vehicleManagementClient.VehicleAsync(option, ct);
                }
                catch (ForbiddenException)
                {
                    issues.Add(PlanningIssues.VehicleNotEligible);
                    continue;
                }
                if (
                    vehicle.VehicleId != option.VehicleId
                    || vehicle.SchoolId != option.SchoolId
                    || vehicle.Revision < 1
                    || vehicle.ValidUntil <= now
                    || !vehicle.GateSupported
                )
                {
                    issues.Add(PlanningIssues.CheckUnavailable);
                }
                else if (
                    !vehicle.Eligible
                    || vehicle.TeacherId != option.TeacherId
                    || vehicle.BranchId != option.BranchId
                    || vehicle.Category != option.Category
                )
                {
                    issues.Add(PlanningIssues.VehicleNotEligible);
                }
            }
            return issues.Count > 0 ? issues.Distinct().ToArray() : null;
        }
        catch (UnprocessableEntityException e)
        {
            return [PlanningIssues.Prefix + e.Reason.Code];
        }
        catch (ConflictException e)
        {
            return [PlanningIssues.Prefix + e.Reason.Code];
        }
        catch (NotFoundException)
        {
            return [PlanningIssues.ProgrammeOrTrainingNotFound];
        }
        // References were confirmed as this school's when the draft was saved; an owner refusing one now means it cannot be
        // planned (for example an enrollment without an active group association), which the draft names (AC-009).
        catch (ForbiddenException)
        {
            return [PlanningIssues.EnrollmentNotEligible];
        }
        catch (ServiceUnavailableException)
        {
            return [PlanningIssues.CheckUnavailable];
        }
    }

    private async Task<SchedulingRequest> Latest(Guid school, Guid id, CancellationToken ct)
    {
        return (await schedulingRequestRepository.ListRevisionsAsync(school, id, ct))
            .OrderByDescending(x => x.Revision)
            .FirstOrDefault()
            ?? throw new NotFoundException(FailureReasons.NotFound);
    }

    private async Task<(SchedulingRequest Row, SchedulingRequestInputs Inputs)> PlanningRead(
        Guid school,
        Guid id,
        int revision,
        CancellationToken ct
    )
    {
        SchedulingRules.Revision(revision);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var row = await Latest(school, id, ct);
        if (row.Revision != revision)
        {
            throw new ConflictException(FailureReasons.RevisionConflict);
        }

        return (row, Wire.Read<SchedulingRequestInputs>(row.InputsJson));
    }

    private async Task<PlanningBasis> ResolvePlan(
        SchedulingRequestInputs inputs,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        // What the owners said when the draft was saved is advice; the submission asks them again.
        inputs = inputs with { Issues = null };
        if (Missing(inputs).Length > 0)
        {
            throw new BadRequestException(FailureReasons.DraftIncomplete);
        }

        if (TooLong(inputs))
        {
            throw new BadRequestException(FailureReasons.PlanningHorizonExceeded);
        }

        var plan = await learningTrackingClient.PlanAsync(inputs, actor, ct);
        if (
            plan.Demands is null
            || plan.Demands.Any(x => x is null || x.Options is null || x.Options.Any(o => o is null))
            || !plan.Complete
            || plan.SchoolId != inputs.SchoolId
            || plan.ProgramVersionId != inputs.ProgramVersionId
            || string.IsNullOrWhiteSpace(plan.Version)
            || plan.Demands.Select(x => x.DemandId).Distinct().Count() != plan.Demands.Length
        )
        {
            throw new ServiceUnavailableException(FailureReasons.PlanningInputsUnavailable);
        }

        if (plan.Demands.Length == 0)
        {
            throw new UnprocessableEntityException(FailureReasons.NoRemainingTrainingDemand);
        }

        if (
            plan.Demands.Any(x => x.Count < 1 || x.DurationMinutes < 1 || x.Options.Length == 0)
            || plan.Demands.Sum(x => x.Count) > options.MaximumLessons
            || plan.Demands.Sum(x => x.Options.Length) > 1000
        )
        {
            throw new BadRequestException(FailureReasons.PlanningLimitExceeded);
        }

        var snapshots = new List<SchoolSnapshot>();
        foreach (var demand in plan.Demands)
        {
            foreach (var option in demand.Options)
            {
                if (
                    option.SchoolId != inputs.SchoolId
                    || (option.EndsAt - option.StartsAt).TotalMinutes != demand.DurationMinutes
                    || !(inputs.TeacherIds ?? []).Contains(option.TeacherId)
                    || option.EnrollmentId is Guid en && !(inputs.EnrollmentIds ?? []).Contains(en)
                    || option.GroupId is Guid group && !(inputs.GroupIds ?? []).Contains(group)
                    || option.VehicleId is Guid vehicle && !(inputs.VehicleIds ?? []).Contains(vehicle)
                    || !(inputs.Windows ?? []).Any(w => w.StartsAt <= option.StartsAt && w.EndsAt >= option.EndsAt)
                )
                {
                    throw new ServiceUnavailableException(FailureReasons.InvalidPlanningInputs);
                }

                var zone = TimeZoneInfo.FindSystemTimeZoneById(SchedulingRuleEngine.TimeZoneId);
                var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(option.StartsAt, zone).DateTime);
                if (day < inputs.PlanningStart || day > inputs.PlanningEnd)
                {
                    throw new ServiceUnavailableException(FailureReasons.InvalidPlanningInputs);
                }

                snapshots.Add(await accessService.AuthorizeLessonAsync(option, demand.Kind, actor, ct));
            }
        }

        return new(plan, snapshots.ToArray(), []);
    }

    private bool TooLong(SchedulingRequestInputs x)
    {
        return x.PlanningStart is DateOnly first
            && x.PlanningEnd is DateOnly last
            && last.DayNumber - first.DayNumber >= options.MaximumPlanningDays;
    }

    private static string[] Missing(SchedulingRequestInputs x)
    {
        var list = new List<string>();
        if (x.ProgramVersionId is null || x.ProgramVersionId == Guid.Empty)
        {
            list.Add("ProgrammeVersion");
        }

        if ((x.EnrollmentIds?.Length ?? 0) + (x.GroupIds?.Length ?? 0) == 0)
        {
            list.Add("EnrollmentsOrGroups");
        }

        if (x.TeacherIds is null || x.TeacherIds.Length == 0)
        {
            list.Add("Teachers");
        }

        if (x.PlanningStart is null || x.PlanningEnd is null || x.PlanningEnd < x.PlanningStart)
        {
            list.Add("PlanningPeriod");
        }

        if (x.Windows is null || x.Windows.Length == 0)
        {
            list.Add("TimeWindows");
        }
        // AC-009/AC-084: a draft with a wrong window is kept and reported, it is not refused.
        else if (x.Windows.Any(w => w is null || w.StartsAt >= w.EndsAt))
        {
            list.Add("InvalidTimeWindow");
        }

        list.AddRange(x.Issues ?? []);
        return list.ToArray();
    }

    // What the owners said at save time concerns the draft only: a submitted request passed their checks again.
    private static SchedulingRequestDto RequestDto(SchedulingRequest x)
    {
        return new(
            x.Id,
            x.Revision,
            x.SchoolId,
            x.Status,
            Missing(
                x.Status == RequestStatus.Draft
                    ? Wire.Read<SchedulingRequestInputs>(x.InputsJson)
                    : Wire.Read<SchedulingRequestInputs>(x.InputsJson) with
                    {
                        Issues = null,
                    }
            )
        );
    }
}
