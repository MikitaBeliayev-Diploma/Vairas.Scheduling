namespace Vairas.Scheduling.Business.Interfaces;

public interface IVehicleBlockService
{
    Task<BlockOutcome> BlockAsync(CreateBlockRequest r, string workload, CancellationToken ct);

    Task<BlockOutcome> GetOutcomeAsync(Guid school, Guid operation, CancellationToken ct);

    Task<BlockOutcome> ReleaseAsync(Guid block, ReleaseBlockRequest r, string workload, CancellationToken ct);
}
