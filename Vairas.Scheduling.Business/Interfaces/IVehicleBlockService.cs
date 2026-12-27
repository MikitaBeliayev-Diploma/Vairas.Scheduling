namespace Vairas.Scheduling.Business.Interfaces;

public interface IVehicleBlockService
{
    Task<VehicleBlockOutcomeDto> BlockAsync(CreateVehicleBlockCommand r, string workload, CancellationToken ct);

    Task<VehicleBlockOutcomeDto> GetOutcomeAsync(Guid school, Guid operation, CancellationToken ct);

    Task<VehicleBlockOutcomeDto> ReleaseAsync(
        Guid block,
        ReleaseVehicleBlockCommand r,
        string workload,
        CancellationToken ct
    );
}
