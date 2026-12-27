namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class LessonReviewRepository(SchedulingDbContext db) : ILessonReviewRepository
{
    public Task<LessonReview?> FindAsync(Guid schoolId, Guid reviewId, CancellationToken ct)
    {
        return db.Set<LessonReview>().SingleOrDefaultAsync(x => x.Id == reviewId && x.SchoolId == schoolId, ct);
    }

    public async Task<IReadOnlyList<LessonReview>> ListAsync(Guid schoolId, bool includeResolved, CancellationToken ct)
    {
        return await db.Set<LessonReview>()
            .Where(x => x.SchoolId == schoolId && (includeResolved || x.ResolvedAt == null))
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<LessonReview>> ListBySourceEventAsync(Guid sourceEventId, CancellationToken ct)
    {
        return await db.Set<LessonReview>().Where(x => x.SourceEventId == sourceEventId).ToArrayAsync(ct);
    }

    public void Add(LessonReview review)
    {
        db.Add(review);
    }
}
