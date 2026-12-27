namespace Vairas.Scheduling.Domain.Entities;

public sealed class SchoolBarrier
{
    public required Guid SchoolId { get; set; }
    public long RevisionFloor { get; set; }
    public Guid? PendingOperationId { get; set; }
}
