namespace Vairas.Scheduling.Business.Interfaces;

public interface IVehicleGateAuthority
{
    Task RequireOwnershipAsync(Guid school, Guid vehicle, CancellationToken ct);
}
