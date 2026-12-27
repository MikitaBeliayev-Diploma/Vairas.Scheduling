namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The events of other services that were already processed. They belong to no school.</summary>
public interface IIntegrationInboxRepository
{
    Task<IntegrationInbox?> FindAsync(Guid eventId, CancellationToken ct);

    void Add(IntegrationInbox message);
}
