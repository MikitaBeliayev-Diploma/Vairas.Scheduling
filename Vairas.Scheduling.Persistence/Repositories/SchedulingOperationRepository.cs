namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class SchedulingOperationRepository(SchedulingDbContext db) : ISchedulingOperationRepository
{
    public Task<SchedulingOperation?> FindAsync(Guid operationId, CancellationToken ct)
    {
        return db.Set<SchedulingOperation>().SingleOrDefaultAsync(x => x.Id == operationId, ct);
    }

    public Task<SchedulingOperation?> FindAsync(Guid schoolId, Guid operationId, CancellationToken ct)
    {
        return db.Set<SchedulingOperation>()
            .SingleOrDefaultAsync(x => x.Id == operationId && x.SchoolId == schoolId, ct);
    }

    public async Task<IReadOnlyList<SchedulingOperation>> ListCommittedOfRequestAsync(
        Guid schoolId,
        Guid requestId,
        string actionType,
        CancellationToken ct
    )
    {
        return await db.Set<SchedulingOperation>()
            .Where(x =>
                x.SchoolId == schoolId
                && x.RequestId == requestId
                && x.ActionType == actionType
                && x.Status == OperationStatus.Committed
            )
            .ToArrayAsync(ct);
    }

    public void Add(SchedulingOperation operation)
    {
        db.Add(operation);
    }

    public void AddRule(SchedulingOperationRule rule)
    {
        db.Add(rule);
    }
}
