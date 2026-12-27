namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class SchoolTransitionRepository(SchedulingDbContext db) : ISchoolTransitionRepository
{
    public Task<SchoolTransition?> FindAsync(Guid operationId, CancellationToken ct)
    {
        return db.Set<SchoolTransition>().SingleOrDefaultAsync(x => x.Id == operationId, ct);
    }

    public Task<SchoolTransition?> FindAsync(Guid schoolId, Guid operationId, CancellationToken ct)
    {
        return db.Set<SchoolTransition>().SingleOrDefaultAsync(x => x.SchoolId == schoolId && x.Id == operationId, ct);
    }

    public Task<SchoolBarrier?> FindBarrierAsync(Guid schoolId, CancellationToken ct)
    {
        return db.Set<SchoolBarrier>().SingleOrDefaultAsync(x => x.SchoolId == schoolId, ct);
    }

    public void Add(SchoolTransition transition)
    {
        db.Add(transition);
    }

    public void AddBarrier(SchoolBarrier barrier)
    {
        db.Add(barrier);
    }
}
