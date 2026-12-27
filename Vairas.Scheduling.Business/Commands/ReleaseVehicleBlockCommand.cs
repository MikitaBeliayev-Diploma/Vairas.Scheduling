namespace Vairas.Scheduling.Business.Commands;

/// <summary>Release exactly the block acquired by the original operation.</summary>
public sealed record ReleaseVehicleBlockCommand(
    Guid SchoolId,
    Guid OperationId,
    Guid ReleaseOperationId,
    string Reason
);
