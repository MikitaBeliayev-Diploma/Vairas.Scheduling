namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The queue of events the outbox worker publishes.</summary>
public interface IOutboxQueueRepository
{
    /// <summary>Takes the next message that is due, for a minute; null when there is none.</summary>
    Task<OutboxMessage?> ClaimAsync(CancellationToken ct);

    /// <summary>Records that the message was sent, or that it has to be tried again later.</summary>
    Task FinishAsync(Guid id, Guid lease, bool sent, CancellationToken ct);

    Task<OutboxStats> StatsAsync(CancellationToken ct);
}
