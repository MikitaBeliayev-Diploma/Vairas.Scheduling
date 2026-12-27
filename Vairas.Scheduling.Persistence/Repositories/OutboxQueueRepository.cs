namespace Vairas.Scheduling.Persistence.Repositories;

/// <summary>
/// The queue the outbox worker reads. The worker connects with a database role of its own, so every call opens a
/// context on that connection instead of using the context of a request.
/// </summary>
public sealed class OutboxQueueRepository(string connectionString) : IOutboxQueueRepository
{
    public async Task<OutboxStats> StatsAsync(CancellationToken ct)
    {
        await using var db = CreateContext();
        return await db
            .Database.SqlQueryRaw<OutboxStats>(
                """
                SELECT count(*) AS "Pending",COALESCE(GREATEST(0,EXTRACT(EPOCH FROM clock_timestamp()-min(occurred_at))),0)::double precision AS "OldestAgeSeconds"
                FROM outbox_message WHERE published_at IS NULL
                """
            )
            .SingleAsync(ct);
    }

    /// <summary>
    /// Takes the oldest message that is due and not leased, skipping the ones another worker holds. A lease has no
    /// equivalent in EF Core, so the statement stays raw SQL.
    /// </summary>
    public async Task<OutboxMessage?> ClaimAsync(CancellationToken ct)
    {
        await using var db = CreateContext();
        var lease = Guid.NewGuid();
        var rows = await db.Set<OutboxMessage>()
            .FromSqlInterpolated(
                $"""
                UPDATE outbox_message SET lease_id={lease}, lease_until=clock_timestamp()+interval '1 minute',attempts=attempts+1
                WHERE id=(SELECT id FROM outbox_message WHERE published_at IS NULL AND available_at<=clock_timestamp()
                AND (lease_until IS NULL OR lease_until<clock_timestamp()) ORDER BY occurred_at,id FOR UPDATE SKIP LOCKED LIMIT 1)
                RETURNING *
                """
            )
            .AsNoTracking()
            .ToArrayAsync(ct);
        return rows.SingleOrDefault();
    }

    /// <summary>Marks the message published, or makes it due again later; only the holder of the lease can do either.</summary>
    public async Task FinishAsync(Guid id, Guid lease, bool sent, CancellationToken ct)
    {
        await using var db = CreateContext();
        if (sent)
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE outbox_message SET published_at=clock_timestamp(),lease_id=NULL,lease_until=NULL WHERE id={id} AND lease_id={lease}",
                ct
            );
        }
        else
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE outbox_message SET available_at=clock_timestamp()+make_interval(secs => LEAST(300,(1 << LEAST(attempts,8)))),lease_id=NULL,lease_until=NULL WHERE id={id} AND lease_id={lease}",
                ct
            );
        }
    }

    private SchedulingDbContext CreateContext()
    {
        return new SchedulingDbContext(
            new DbContextOptionsBuilder<SchedulingDbContext>().UseScheduling(connectionString).Options
        );
    }
}
