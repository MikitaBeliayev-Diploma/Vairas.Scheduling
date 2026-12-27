namespace Vairas.Scheduling.Integrations;

public sealed class SchoolManagementClient(IDependencyClient dependencies, IOptions<DependencyOptions> settings)
    : ISchoolManagementClient
{
    private readonly DependencyOptions options = settings.Value;

    public Task<SchoolSnapshot> SchoolAsync(
        CreateLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct,
        bool allocating = true
    )
    {
        return dependencies.SendAsync<SchoolSnapshot>(
            options.SchoolBaseUrl,
            IntegrationConstants.SchoolSnapshotPath,
            new
            {
                request,
                actorUserId = actor.UserId,
                allocating,
            },
            null,
            ct
        );
    }

    public Task<SchoolSnapshot> AccessAsync(Guid school, SchedulingActor actor, CancellationToken ct)
    {
        return dependencies.SendAsync<SchoolSnapshot>(
            options.SchoolBaseUrl,
            string.Format(IntegrationConstants.SchoolAccessPathFormat, school, actor.UserId),
            null,
            null,
            ct
        );
    }

    public async Task<string[]> ConfirmDraftReferencesAsync(
        SchedulingRequestInputs draft,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        if ((draft.EnrollmentIds?.Length ?? 0) + (draft.GroupIds?.Length ?? 0) + (draft.TeacherIds?.Length ?? 0) == 0)
        {
            return [];
        }

        var result = await dependencies.SendAsync<DraftReferencesResponse>(
            options.SchoolBaseUrl,
            IntegrationConstants.PlanningReferencesPath,
            new
            {
                schoolId = draft.SchoolId,
                actorUserId = actor.UserId,
                enrollmentIds = draft.EnrollmentIds ?? [],
                groupIds = draft.GroupIds ?? [],
                teacherIds = draft.TeacherIds ?? [],
            },
            null,
            ct
        );
        if (!result.Allowed || result.SchoolId != draft.SchoolId || result.ActorUserId != actor.UserId)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        if (result.IneligibleTeacherIds is not { Length: > 0 } ended)
        {
            return [];
        }

        if (ended.Any(x => !(draft.TeacherIds ?? []).Contains(x)))
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidReferenceBasis);
        }

        return [PlanningIssues.TeacherNotCurrent];
    }

    public async Task ConfirmRuleScopeAsync(
        PublishSchedulingRuleCommand request,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var result = await dependencies.SendAsync<RuleScopeResponse>(
            options.SchoolBaseUrl,
            IntegrationConstants.SchoolRuleScopePath,
            new
            {
                request.SchoolId,
                actorUserId = actor.UserId,
                request.ScopeKind,
                request.ScopeResourceId,
            },
            null,
            ct
        );
        if (!result.Confirms(request, actor))
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
    }

    public Task<SchoolDecision> DecisionAsync(Guid school, Guid operation, CancellationToken ct)
    {
        return dependencies.SendAsync<SchoolDecision>(
            options.SchoolBaseUrl,
            string.Format(IntegrationConstants.SchoolDecisionPathFormat, operation, school),
            null,
            null,
            ct
        );
    }
}
