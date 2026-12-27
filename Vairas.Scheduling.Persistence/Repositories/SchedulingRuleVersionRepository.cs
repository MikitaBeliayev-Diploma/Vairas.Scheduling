namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class SchedulingRuleVersionRepository(SchedulingDbContext db) : ISchedulingRuleVersionRepository
{
    public Task<SchedulingRuleVersion?> FindAsync(Guid schoolId, Guid ruleVersionId, CancellationToken ct)
    {
        return db.Set<SchedulingRuleVersion>()
            .SingleOrDefaultAsync(x => x.SchoolId == schoolId && x.Id == ruleVersionId, ct);
    }

    public async Task<IReadOnlyList<SchedulingRuleVersion>> ListApplicableAsync(Guid schoolId, CancellationToken ct)
    {
        return await db.Set<SchedulingRuleVersion>()
            .Where(x => x.SchoolId == schoolId || x.SchoolId == null)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<SchedulingRuleVersion>> ListApplicableAsync(
        Guid schoolId,
        Guid ruleId,
        CancellationToken ct
    )
    {
        return await db.Set<SchedulingRuleVersion>()
            .Where(x => (x.SchoolId == schoolId || x.SchoolId == null) && x.RuleId == ruleId)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<SchedulingRuleVersion>> ListRevisionsAsync(Guid ruleId, CancellationToken ct)
    {
        return await db.Set<SchedulingRuleVersion>().Where(x => x.RuleId == ruleId).ToArrayAsync(ct);
    }

    public void Add(SchedulingRuleVersion version)
    {
        db.Add(version);
    }
}
