namespace Vairas.Scheduling.Business.Models;

/// <summary>Vehicle evidence must be protected by the same Scheduling gate protocol.</summary>
public sealed record VehicleSnapshot(
    Guid VehicleId,
    Guid SchoolId,
    Guid TeacherId,
    Guid BranchId,
    string Category,
    long Revision,
    bool Eligible,
    bool GateSupported,
    DateTimeOffset ValidUntil
);
