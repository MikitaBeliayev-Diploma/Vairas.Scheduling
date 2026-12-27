namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>What Scheduling asks Vehicle Management, the owner of vehicles.</summary>
public interface IVehicleManagementClient
{
    /// <summary>Whether the vehicle of a lesson may be used for it.</summary>
    Task<VehicleSnapshot> VehicleAsync(CreateLessonCommand request, CancellationToken ct);

    /// <summary>Fails unless the vehicle belongs to the school now.</summary>
    Task RequireOwnershipAsync(Guid school, Guid vehicle, CancellationToken ct);

    /// <summary>Denies a rule about a vehicle the actor's school does not own.</summary>
    Task ConfirmRuleScopeAsync(PublishSchedulingRuleCommand request, SchedulingActor actor, CancellationToken ct);
}
