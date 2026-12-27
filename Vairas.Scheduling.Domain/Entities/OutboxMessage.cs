namespace Vairas.Scheduling.Domain.Entities;

public sealed class OutboxMessage
{
    public required Guid Id { get; set; }
    public required Guid SchoolId { get; set; }
    public required Guid AggregateId { get; set; }
    public int AggregateVersion { get; set; }
    public string EventType { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset AvailableAt { get; set; }
    public Guid? LeaseId { get; set; }
    public DateTimeOffset? LeaseUntil { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public int Attempts { get; set; }

    /// <summary>Correlation ID of the request or message that caused the event; carried to subscribers unchanged.</summary>
    [System.ComponentModel.DataAnnotations.MaxLength(128)]
    public string? CorrelationId { get; set; }

    /// <summary>W3C trace context of the causing operation, so the publication continues the same trace.</summary>
    [System.ComponentModel.DataAnnotations.MaxLength(64)]
    public string? TraceParent { get; set; }
}
