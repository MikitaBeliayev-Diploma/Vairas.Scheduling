namespace Vairas.Scheduling.Domain.Entities;

public sealed class VehicleGuard
{
    public required Guid VehicleId { get; set; }
    public required Guid SchoolId { get; set; }
}
