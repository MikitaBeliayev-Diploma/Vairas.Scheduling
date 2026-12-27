namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// The scheduling rules of a school and their versions.
/// </summary>
public sealed class SchedulingRuleService(
    IUnitOfWork unitOfWork,
    ISchedulingRequestRepository schedulingRequestRepository,
    ISchedulingRuleVersionRepository schedulingRuleVersionRepository,
    ISchedulingAccessService accessService,
    ISchedulingOperationService operationService,
    ISchoolManagementClient schoolManagementClient,
    IVehicleManagementClient vehicleManagementClient,
    TimeProvider clock
) : ISchedulingRuleService
{
    public async Task<SchedulingRuleDto> GetAsync(
        Guid school,
        Guid version,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var row = await schedulingRuleVersionRepository.FindAsync(school, version, ct)
            ?? throw new NotFoundException(FailureReasons.NotFound);
        return new(row.Id, row.RuleId, row.Revision, row.VerificationStatus);
    }

    /// <summary>
    /// School rule history (newest first) plus the verified legal baseline that applies to the school. With
    /// <paramref name="effectiveOnly"/> only the latest revision of each rule that is effective now is returned.
    /// </summary>
    public async Task<SchedulingRuleVersionDto[]> ListVersionsAsync(
        Guid school,
        Guid? ruleId,
        bool effectiveOnly,
        int limit,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        if (limit is < 1 or > 200)
        {
            throw new BadRequestException(FailureReasons.ValidationFailed);
        }

        await accessService.RequireAdministratorAsync(school, actor, ct);
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var rows = ruleId is Guid rule
            ? await schedulingRuleVersionRepository.ListApplicableAsync(school, rule, ct)
            : await schedulingRuleVersionRepository.ListApplicableAsync(school, ct);
        var latest = rows.GroupBy(x => x.RuleId).ToDictionary(g => g.Key, g => g.Max(x => x.Revision));
        var now = clock.GetUtcNow();
        return rows.Select(x =>
            {
                var superseded = latest[x.RuleId] > x.Revision;
                return new SchedulingRuleVersionDto(
                    x.Id,
                    x.RuleId,
                    x.Revision,
                    x.RuleCode,
                    x.SourceKind,
                    x.Severity,
                    x.ScopeKind,
                    x.ScopeResourceId,
                    x.NumericLimit,
                    x.Unit,
                    x.EffectiveFrom,
                    x.EffectiveTo,
                    x.VerificationStatus,
                    superseded,
                    !superseded && x.EffectiveFrom <= now && (x.EffectiveTo is null || x.EffectiveTo > now)
                );
            })
            .Where(x => !effectiveOnly || x.EffectiveNow)
            .OrderByDescending(x => x.EffectiveFrom)
            .ThenByDescending(x => x.Revision)
            .ThenBy(x => x.RuleVersionId)
            .Take(limit)
            .ToArray();
    }

    public async Task<SchedulingRuleDto> PublishAsync(
        PublishSchedulingRuleCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var prior = await operationService.FindRecordedAsync<SchedulingRuleDto>(
            request.SchoolId,
            operation,
            OperationActions.PublishRule,
            request.RuleId,
            request,
            actor,
            ct
        );
        if (prior.Found)
        {
            return prior.Value!;
        }

        var access = await accessService.RequireAdministratorAsync(request.SchoolId, actor, ct);
        if (!access.RuleOwner)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        SchedulingRules.Reason(request.Reason);
        SchedulingRules.Reason(request.SourceReference);
        var unit = request.RuleType == RuleCodes.SchoolMinDaysBetweenPractical ? RuleUnits.Days : RuleUnits.Lessons;
        if (
            !new[]
            {
                RuleCodes.SchoolMaxPracticalLessonsPerWeek,
                RuleCodes.SchoolMaxTheoryLessonsPerWeek,
                RuleCodes.SchoolMinDaysBetweenPractical,
                RuleCodes.SchoolMaxLessonsPerDay,
            }.Contains(request.RuleType)
            || request.Unit != unit
            || request.Value <= 0
            || request.Value > 10000
            || request.Severity is not (RuleSeverities.Hard or RuleSeverities.Preference)
            || request.ScopeKind
                is not (
                    RuleScopeKinds.School
                    or RuleScopeKinds.Student
                    or RuleScopeKinds.Group
                    or RuleScopeKinds.Instructor
                    or RuleScopeKinds.Vehicle
                    or RuleScopeKinds.Branch
                )
            || (request.ScopeKind == RuleScopeKinds.School) != (request.ScopeResourceId is null)
            || request.EffectiveTo <= request.EffectiveFrom
            || request.ExpectedRevision < 0
            || (request.RuleId is null) != (request.ExpectedRevision == 0)
        )
        {
            throw new BadRequestException(FailureReasons.InvalidSchoolRule);
        }
        // Resource ownership is verified by the dedicated School authority adapter before publication.
        if (request.ScopeResourceId is not null)
        {
            await (
                request.ScopeKind == RuleScopeKinds.Vehicle
                    ? vehicleManagementClient.ConfirmRuleScopeAsync(request, actor, ct)
                    : schoolManagementClient.ConfirmRuleScopeAsync(request, actor, ct)
            );
        }

        return await operationService.RunAsync(
            request.SchoolId,
            operation,
            OperationActions.PublishRule,
            request.RuleId,
            request,
            actor,
            access,
            async (transaction, now) =>
            {
                var ruleId = request.RuleId ?? Guid.NewGuid();
                var previous = (await schedulingRuleVersionRepository.ListRevisionsAsync(ruleId, ct))
                    .OrderByDescending(x => x.Revision)
                    .FirstOrDefault();
                if (
                    previous is not null
                    && (previous.SchoolId != request.SchoolId || previous.SourceKind != RuleSourceKinds.School)
                )
                {
                    throw new NotFoundException(FailureReasons.NotFound);
                }

                if ((previous?.Revision ?? 0) != request.ExpectedRevision)
                {
                    throw new ConflictException(FailureReasons.RevisionConflict);
                }

                var version = new SchedulingRuleVersion
                {
                    Id = Guid.NewGuid(),
                    RuleId = ruleId,
                    Revision = request.ExpectedRevision + 1,
                    SourceKind = RuleSourceKinds.School,
                    SchoolId = request.SchoolId,
                    RuleCode = request.RuleType,
                    Severity = request.Severity,
                    OverridePolicy = RuleOverridePolicies.SchoolEditable,
                    ScopeKind = request.ScopeKind,
                    ScopeResourceId = request.ScopeResourceId,
                    NumericLimit = request.Value,
                    Unit = request.Unit,
                    EffectiveFrom = request.EffectiveFrom.ToUniversalTime(),
                    EffectiveTo = request.EffectiveTo?.ToUniversalTime(),
                    SourceReference = request.SourceReference,
                    VerificationStatus = RuleVerificationStatuses.Verified,
                    DecidedAt = now,
                    DecidedByUserId = actor.UserId,
                    CreatedByUserId = actor.UserId,
                    CreatedAt = now,
                    DecisionReason = request.Reason,
                };
                schedulingRuleVersionRepository.Add(version);
                foreach (var proposal in await schedulingRequestRepository.ListReadyAsync(request.SchoolId, ct))
                {
                    proposal.Status = RequestStatus.Stale;
                }

                return new SchedulingRuleDto(version.Id, ruleId, version.Revision, RuleVerificationStatuses.Verified);
            },
            ct
        );
    }
}
