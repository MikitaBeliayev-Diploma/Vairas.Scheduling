namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class VehicleBlockRepository(SchedulingDbContext db) : IVehicleBlockRepository
{
    public Task<VehicleBlock?> FindAsync(Guid schoolId, Guid blockId, Guid operationId, CancellationToken ct)
    {
        return db.VehicleBlocks.SingleOrDefaultAsync(
            x => x.Id == blockId && x.SchoolId == schoolId && x.OperationId == operationId,
            ct
        );
    }

    public Task<bool> HasActiveAsync(Guid vehicleId, CancellationToken ct)
    {
        return db.VehicleBlocks.AnyAsync(x => x.VehicleId == vehicleId && x.Status == VehicleBlockStatuses.Active, ct);
    }

    /// <summary>
    /// A row lock has no equivalent in EF Core, so both statements stay raw SQL. The guard row is created on first
    /// use; the row-level security hides it when it belongs to another school.
    /// </summary>
    public async Task<bool> LockVehicleAsync(Guid schoolId, Guid vehicleId, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT INTO vehicle_guard(vehicle_id,school_id) VALUES({vehicleId},{schoolId}) ON CONFLICT DO NOTHING",
            ct
        );
        var guard = await db
            .VehicleGuards.FromSqlInterpolated(
                $"SELECT * FROM vehicle_guard WHERE vehicle_id={vehicleId} AND school_id={schoolId} FOR UPDATE"
            )
            .SingleOrDefaultAsync(ct);
        return guard is not null;
    }

    public void Add(VehicleBlock block)
    {
        db.Add(block);
    }
}
