namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class SchedulingRequestRepository(SchedulingDbContext db) : ISchedulingRequestRepository
{
    public Task<SchedulingRequest?> FindAsync(Guid schoolId, Guid requestId, int revision, CancellationToken ct)
    {
        return db.Set<SchedulingRequest>()
            .SingleOrDefaultAsync(x => x.SchoolId == schoolId && x.Id == requestId && x.Revision == revision, ct);
    }

    public async Task<IReadOnlyList<SchedulingRequest>> ListRevisionsAsync(
        Guid schoolId,
        Guid requestId,
        CancellationToken ct
    )
    {
        return await db.Set<SchedulingRequest>()
            .Where(x => x.Id == requestId && x.SchoolId == schoolId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<SchedulingRequest>> ListAsync(Guid schoolId, CancellationToken ct)
    {
        return await db.Set<SchedulingRequest>().Where(x => x.SchoolId == schoolId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<SchedulingRequest>> ListReadyAsync(Guid schoolId, CancellationToken ct)
    {
        return await db.Set<SchedulingRequest>()
            .Where(x => x.SchoolId == schoolId && x.Status == RequestStatus.Ready)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<SchedulingRequestEnrollment>> ListEnrollmentsAsync(
        Guid requestId,
        int revision,
        CancellationToken ct
    )
    {
        return await db.Set<SchedulingRequestEnrollment>()
            .Where(x => x.RequestId == requestId && x.RequestRevision == revision)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<SchedulingRequestGroup>> ListGroupsAsync(
        Guid requestId,
        int revision,
        CancellationToken ct
    )
    {
        return await db.Set<SchedulingRequestGroup>()
            .Where(x => x.RequestId == requestId && x.RequestRevision == revision)
            .ToArrayAsync(ct);
    }

    public void Add(SchedulingRequest request)
    {
        db.Add(request);
    }

    public void AddEnrollment(SchedulingRequestEnrollment enrollment)
    {
        db.Add(enrollment);
    }

    public void AddGroup(SchedulingRequestGroup group)
    {
        db.Add(group);
    }

    public void AddWindow(SchedulingRequestWindow window)
    {
        db.Add(window);
    }

    public void AddResource(SchedulingRequestResource resource)
    {
        db.Add(resource);
    }

    public void AddRule(SchedulingRequestRule rule)
    {
        db.Add(rule);
    }
}
