namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The blocks Vehicle Management puts on a vehicle, and the lock that orders bookings and blocks of one vehicle.</summary>
public interface IVehicleBlockRepository
{
    /// <summary>The block the operation created.</summary>
    Task<VehicleBlock?> FindAsync(Guid schoolId, Guid blockId, Guid operationId, CancellationToken ct);

    Task<bool> HasActiveAsync(Guid vehicleId, CancellationToken ct);

    /// <summary>
    /// Locks the vehicle until the transaction ends, so that a booking and a block of the same vehicle never run at
    /// the same time. False when the vehicle is already guarded for another school.
    /// </summary>
    Task<bool> LockVehicleAsync(Guid schoolId, Guid vehicleId, CancellationToken ct);

    void Add(VehicleBlock block);
}
