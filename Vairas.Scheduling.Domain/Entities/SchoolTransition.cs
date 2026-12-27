namespace Vairas.Scheduling.Domain.Entities;

public sealed class SchoolTransition
{
    public required Guid Id { get; set; }
    public required Guid SchoolId { get; set; }
    public long BeforeRevision { get; set; }
    public long AfterRevision { get; set; }
    public string Fingerprint { get; set; } = "";
    public string PayloadJson { get; set; } = "";
    public string Status { get; set; } = TransitionStatuses.Prepared;
    public DateTimeOffset CreatedAt { get; set; }
}
