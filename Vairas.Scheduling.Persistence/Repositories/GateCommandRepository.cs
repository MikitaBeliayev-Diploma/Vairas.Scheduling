namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class GateCommandRepository(SchedulingDbContext db) : IGateCommandRepository
{
    public Task<GateCommand?> FindAsync(Guid operationId, CancellationToken ct)
    {
        return db.Set<GateCommand>().SingleOrDefaultAsync(x => x.Id == operationId, ct);
    }

    public Task<GateCommand?> FindAsync(Guid schoolId, Guid operationId, CancellationToken ct)
    {
        return db.Set<GateCommand>().SingleOrDefaultAsync(x => x.SchoolId == schoolId && x.Id == operationId, ct);
    }

    public void Add(GateCommand command)
    {
        db.Add(command);
    }
}
