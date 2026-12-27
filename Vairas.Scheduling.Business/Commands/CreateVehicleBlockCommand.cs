namespace Vairas.Scheduling.Business.Commands;

/// <summary>Immediate open-ended vehicle block, owned by one immutable Saga command.</summary>
public sealed record CreateVehicleBlockCommand(
    Guid SchoolId,
    Guid OperationId,
    Guid VehicleId,
    string Reason,
    string ConflictPolicy
);
