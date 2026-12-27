namespace Vairas.Scheduling.Controllers.Internal.Responses;

/// <summary>Stable vehicle gate outcome, including deterministic rejection.</summary>
public sealed record BlockOutcome(
    Guid OperationId,
    Guid VehicleId,
    string Status,
    DateTimeOffset UpdatedAt,
    Guid? BlockId = null,
    string? ErrorCode = null
);
