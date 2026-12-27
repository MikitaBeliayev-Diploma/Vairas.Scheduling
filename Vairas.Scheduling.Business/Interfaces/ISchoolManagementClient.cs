namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>What Scheduling asks School Management, the owner of schools, their people and their groups.</summary>
public interface ISchoolManagementClient
{
    /// <summary>The school, the people and the group a lesson names, as they are now.</summary>
    /// <param name="request">The lesson that is being placed.</param>
    /// <param name="actor">Who asks.</param>
    /// <param name="ct">Cancels the call.</param>
    /// <param name="allocating">False when an existing lesson is only read or completed: an identity hold blocks new allocations, not those.</param>
    Task<SchoolSnapshot> SchoolAsync(
        CreateLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct,
        bool allocating = true
    );

    /// <summary>What the actor may do in the school.</summary>
    Task<SchoolSnapshot> AccessAsync(Guid school, SchedulingActor actor, CancellationToken ct);

    /// <summary>
    /// Every enrollment, group and teacher a draft names must belong to its school; otherwise the call is denied.
    /// Returns the named problems of own but currently ineligible ones.
    /// </summary>
    Task<string[]> ConfirmDraftReferencesAsync(
        SchedulingRequestInputs draft,
        SchedulingActor actor,
        CancellationToken ct
    );

    /// <summary>Denies a rule whose scope, other than a vehicle, the actor's school does not own.</summary>
    Task ConfirmRuleScopeAsync(PublishSchedulingRuleCommand request, SchedulingActor actor, CancellationToken ct);

    /// <summary>What School Management decided about a change of a school it coordinates with Scheduling.</summary>
    Task<SchoolDecision> DecisionAsync(Guid school, Guid operation, CancellationToken ct);
}
