namespace Vairas.Scheduling.Persistence;

public sealed class UnitOfWork(SchedulingDbContext db) : IUnitOfWork
{
    /// <summary>The key of the advisory lock every writing transaction of the service takes.</summary>
    private const long WriterLock = 760125151;

    public Task<IUnitOfWorkTransaction> BeginTransactionAsync(Guid schoolId, bool write, CancellationToken ct)
    {
        return BeginAsync(schoolId, write, ct);
    }

    /// <summary>With no school set, the row-level security hides the rows of every school.</summary>
    public Task<IUnitOfWorkTransaction> BeginSharedTransactionAsync(bool write, CancellationToken ct)
    {
        return BeginAsync(Guid.Empty, write, ct);
    }

    /// <summary>
    /// The statements below have no equivalent in EF Core, so they stay raw SQL. All of them last until the
    /// transaction ends.
    /// </summary>
    private async Task<IUnitOfWorkTransaction> BeginAsync(Guid schoolId, bool write, CancellationToken ct)
    {
        var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted, ct);
        try
        {
            db.ChangeTracker.QueryTrackingBehavior = write
                ? QueryTrackingBehavior.TrackAll
                : QueryTrackingBehavior.NoTracking;
            // Row-level security shows only the rows of this school; without the setting no row of a school is visible.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT set_config('vairas.school_id',{schoolId.ToString("D")},true)",
                ct
            );
            // A statement waits for a lock a few seconds at most instead of hanging.
            await db.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout='3s'", ct);
            if (write)
            {
                // One writer at a time across all schools: a learner, a teacher or a vehicle can be claimed by two
                // schools, so the commands of different schools must not allocate at the same moment either.
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({WriterLock})", ct);
            }

            return new UnitOfWorkTransaction(db, transaction);
        }
        catch
        {
            await transaction.DisposeAsync();
            db.ChangeTracker.Clear();
            throw;
        }
    }
}
