using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Configuration.Options;

namespace Vairas.Scheduling.Integrations;

public sealed class Owners(IDependencyTransport transport, IOptions<DependencyOptions> settings, TimeProvider clock)
    : IOwners,
        ISchoolTransitionAuthority,
        IVehicleGateAuthority
{
    private readonly DependencyOptions options = settings.Value;

    public Task<UserRoleProfiles> UserProfilesAsync(Guid user, CancellationToken ct) =>
        transport.SendAsync<UserRoleProfiles>(
            options.UserManagementBaseUrl,
            $"internal/v1/users/{user:D}/role-profiles",
            null,
            null,
            ct
        );

    public async Task RequireOwnershipAsync(Guid school, Guid vehicle, CancellationToken ct)
    {
        var proof = await transport.SendAsync<VehicleOwnership>(
            Required(options.VehicleBaseUrl),
            $"internal/v1/vehicles/{vehicle:D}/ownership?schoolId={school:D}",
            null,
            null,
            ct
        );
        if (
            proof.SchoolId != school
            || proof.VehicleId != vehicle
            || proof.Revision < 1
            || !proof.GateSupported
            || proof.ValidUntil <= clock.GetUtcNow()
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidVehicleOwnership);
        }
    }

    private sealed record VehicleOwnership(
        Guid SchoolId,
        Guid VehicleId,
        long Revision,
        bool GateSupported,
        DateTimeOffset ValidUntil
    );

    public Task<SchoolSnapshot> SchoolAsync(
        CreateLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct,
        bool allocating = true
    ) =>
        transport.SendAsync<SchoolSnapshot>(
            options.SchoolBaseUrl,
            "internal/v1/scheduling/snapshots",
            new
            {
                request,
                actorUserId = actor.UserId,
                allocating,
            },
            null,
            ct
        );

    public Task<SchoolSnapshot> AccessAsync(Guid school, SchedulingActor actor, CancellationToken ct) =>
        transport.SendAsync<SchoolSnapshot>(
            options.SchoolBaseUrl,
            $"internal/v1/scheduling/access?schoolId={school:D}&actorUserId={actor.UserId:D}",
            null,
            null,
            ct
        );

    private static string Required(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == "https"
            ? url
            : throw new ServiceUnavailableException(FailureReasons.ProviderNotConfigured);

    public Task<VehicleSnapshot> VehicleAsync(CreateLessonCommand r, CancellationToken ct) =>
        transport.SendAsync<VehicleSnapshot>(
            Required(options.VehicleBaseUrl),
            $"internal/v1/vehicles/{r.VehicleId:D}/scheduling-eligibility?schoolId={r.SchoolId:D}&branchId={r.BranchId:D}&teacherId={r.TeacherId:D}&category={Uri.EscapeDataString(r.Category)}",
            null,
            null,
            ct
        );

    public Task<LearningPlan> PlanAsync(SchedulingRequestInputs inputs, SchedulingActor actor, CancellationToken ct) =>
        transport.SendAsync<LearningPlan>(
            Required(options.LearningBaseUrl),
            "internal/v1/scheduling/planning-inputs",
            new { inputs, actorUserId = actor.UserId },
            null,
            ct
        );

    public Task<AssessmentEvidence> AssessmentAsync(
        CreateAssessmentAppointmentCommand request,
        SchedulingActor actor,
        CancellationToken ct
    ) =>
        transport.SendAsync<AssessmentEvidence>(
            Required(options.LearningBaseUrl),
            "internal/v1/scheduling/assessment-evidence",
            new { request, actorUserId = actor.UserId },
            null,
            ct
        );

    public Task<TrainingRequirementEvidence> RequirementAsync(
        Guid school,
        Guid enrollment,
        LessonKind kind,
        SchedulingActor actor,
        CancellationToken ct
    ) =>
        transport.SendAsync<TrainingRequirementEvidence>(
            Required(options.LearningBaseUrl),
            "internal/v1/scheduling/training-requirement",
            new
            {
                schoolId = school,
                enrollmentId = enrollment,
                kind = kind.ToString(),
                actorUserId = actor.UserId,
            },
            null,
            ct
        );

    public Task<Vairas.ConfirmedActions.LessonAuthorization> AuthorizeActionAsync(
        Vairas.ConfirmedActions.LessonAuthorizationQuery query,
        CancellationToken ct
    ) =>
        transport.SendAsync<Vairas.ConfirmedActions.LessonAuthorization>(
            Required(options.ChatBaseUrl),
            "internal/v1/chat/lesson-authorizations/validate",
            query,
            null,
            ct
        );

    public async Task<DateTimeOffset> ConfirmAsync(
        SchedulingActor actor,
        Guid operation,
        string fingerprint,
        CancellationToken ct
    )
    {
        if (actor.ConfirmedAction is { } action)
        {
            var permission = await AuthorizeActionAsync(new(action), ct);
            if (
                !permission.Allowed
                || permission.ConfirmedAt is null
                || permission.ExpiresAt <= clock.GetUtcNow()
                || action.Binding.OperationId != operation
            )
            {
                throw new UnprocessableEntityException(FailureReasons.ConfirmationInvalid);
            }

            return permission.ConfirmedAt.Value;
        }
        // Only a confirmed lesson action carries a confirmation the Chat service can vouch for.
        throw new UnprocessableEntityException(FailureReasons.ConfirmationInvalid);
    }

    public async Task<string[]> ConfirmDraftReferencesAsync(
        SchedulingRequestInputs draft,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var issues = new List<string>();
        if ((draft.EnrollmentIds?.Length ?? 0) + (draft.GroupIds?.Length ?? 0) + (draft.TeacherIds?.Length ?? 0) > 0)
        {
            var result = await transport.SendAsync<DraftReferences>(
                options.SchoolBaseUrl,
                "internal/v1/scheduling/planning-references",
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

            if (result.IneligibleTeacherIds is { Length: > 0 } ended)
            {
                if (ended.Any(x => !(draft.TeacherIds ?? []).Contains(x)))
                {
                    throw new ServiceUnavailableException(FailureReasons.InvalidReferenceBasis);
                }

                issues.Add("Planning:TEACHER_NOT_CURRENT");
            }
        }
        foreach (var vehicle in (draft.VehicleIds ?? []).Distinct())
        {
            await RequireOwnershipAsync(draft.SchoolId, vehicle, ct);
        }

        return issues.ToArray();
    }

    public async Task ConfirmRuleScopeAsync(
        PublishSchedulingRuleCommand request,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var origin = request.ScopeKind == "Vehicle" ? Required(options.VehicleBaseUrl) : options.SchoolBaseUrl;
        var route =
            request.ScopeKind == "Vehicle"
                ? $"internal/v1/vehicles/{request.ScopeResourceId:D}/rule-scope"
                : "internal/v1/scheduling/rule-scope";
        var result = await transport.SendAsync<RuleScope>(
            origin,
            route,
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
        if (
            !result.Allowed
            || result.SchoolId != request.SchoolId
            || result.ActorUserId != actor.UserId
            || result.ScopeKind != request.ScopeKind
            || result.ScopeResourceId != request.ScopeResourceId
        )
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }
    }

    public Task<SchoolDecision> DecisionAsync(Guid school, Guid operation, CancellationToken ct) =>
        transport.SendAsync<SchoolDecision>(
            options.SchoolBaseUrl,
            $"internal/v1/scheduling/coordination/{operation:D}?schoolId={school:D}",
            null,
            null,
            ct
        );

    private sealed record DraftReferences(
        bool Allowed,
        Guid SchoolId,
        Guid ActorUserId,
        Guid[]? IneligibleTeacherIds = null
    );

    private sealed record RuleScope(
        bool Allowed,
        Guid SchoolId,
        Guid ActorUserId,
        string ScopeKind,
        Guid? ScopeResourceId
    );
}
