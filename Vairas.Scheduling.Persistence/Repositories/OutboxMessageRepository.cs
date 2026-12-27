namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class OutboxMessageRepository(SchedulingDbContext db) : IOutboxMessageRepository
{
    public void Add(OutboxMessage message)
    {
        db.Add(message);
    }
}
