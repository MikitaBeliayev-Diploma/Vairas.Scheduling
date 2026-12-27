namespace Vairas.Scheduling.Integrations;

/// <summary>The proof of Vehicle Management that a vehicle belongs to a school.</summary>
public sealed record VehicleOwnershipResponse(
    Guid SchoolId,
    Guid VehicleId,
    long Revision,
    bool GateSupported,
    DateTimeOffset ValidUntil
);
