namespace Vairas.Scheduling.Domain.Entities;

public sealed class VehicleBlock
{
    public required Guid Id { get; set; }
    public required Guid SchoolId { get; set; }
    public required Guid VehicleId { get; set; }
    public required Guid OperationId { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = VehicleBlockStatuses.Active;
    public DateTimeOffset CreatedAt { get; set; }
}
