namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class IntegrationInboxRepository(SchedulingDbContext db) : IIntegrationInboxRepository
{
    public Task<IntegrationInbox?> FindAsync(Guid eventId, CancellationToken ct)
    {
        return db.Set<IntegrationInbox>().SingleOrDefaultAsync(x => x.EventId == eventId, ct);
    }

    public void Add(IntegrationInbox message)
    {
        db.Add(message);
    }
}
