using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Interfaces;

public interface IOwners
{
    Task<Vairas.ConfirmedActions.LessonAuthorization> AuthorizeActionAsync(
        Vairas.ConfirmedActions.LessonAuthorizationQuery query,
        CancellationToken ct
    ) => throw new ServiceUnavailableException(FailureReasons.ConfirmedActionsNotConfigured);

    /// <param name="allocating">False when an existing lesson is only read or completed: an identity hold blocks new allocations, not those.</param>
    Task<SchoolSnapshot> SchoolAsync(
        CreateLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct,
        bool allocating = true
    );
    Task<SchoolSnapshot> AccessAsync(Guid school, SchedulingActor actor, CancellationToken ct);
    Task<VehicleSnapshot> VehicleAsync(CreateLessonCommand request, CancellationToken ct);
    Task<LearningPlan> PlanAsync(SchedulingRequestInputs inputs, SchedulingActor actor, CancellationToken ct);
    Task<AssessmentEvidence> AssessmentAsync(
        CreateAssessmentAppointmentCommand request,
        SchedulingActor actor,
        CancellationToken ct
    );

    /// <summary>Learning Tracking: does an additional lesson of this kind address an outstanding requirement of the enrollment? Fails closed.</summary>
    Task<TrainingRequirementEvidence> RequirementAsync(
        Guid school,
        Guid enrollment,
        LessonKind kind,
        SchedulingActor actor,
        CancellationToken ct
    ) => throw new ServiceUnavailableException(FailureReasons.TrainingRequirementUnavailable);
    Task<DateTimeOffset> ConfirmAsync(SchedulingActor actor, Guid operation, string fingerprint, CancellationToken ct);
    Task ConfirmRuleScopeAsync(PublishSchedulingRuleCommand request, SchedulingActor actor, CancellationToken ct);

    /// <summary>Every enrollment, group, teacher and vehicle a draft names must belong to its school; otherwise the call is denied.</summary>
    /// <summary>Denies a foreign or unknown reference; returns the named problems of own but currently ineligible ones.</summary>
    Task<string[]> ConfirmDraftReferencesAsync(
        SchedulingRequestInputs draft,
        SchedulingActor actor,
        CancellationToken ct
    );

    /// <summary>Resolve a global user's role identifiers for deactivation reconciliation (User Management, profiles.binding.read).</summary>
    Task<UserRoleProfiles> UserProfilesAsync(Guid user, CancellationToken ct) =>
        throw new ServiceUnavailableException(FailureReasons.UserProfilesUnavailable);
}
