namespace Vairas.Scheduling.Persistence;

internal sealed class UnitOfWorkTransaction(SchedulingDbContext db, IDbContextTransaction transaction)
    : IUnitOfWorkTransaction
{
    public Task SaveChangesAsync(CancellationToken ct)
    {
        return db.SaveChangesAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    /// <summary>
    /// One operation runs several short transactions in a row on the same context. Forgetting the tracked entities
    /// here makes the next transaction read the current rows, and keeps changes of a rolled-back transaction from
    /// being saved by a later one.
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await transaction.DisposeAsync();
        db.ChangeTracker.Clear();
    }
}
