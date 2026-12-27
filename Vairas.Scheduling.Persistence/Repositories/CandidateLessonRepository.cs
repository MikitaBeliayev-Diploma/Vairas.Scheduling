namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class CandidateLessonRepository(SchedulingDbContext db) : ICandidateLessonRepository
{
    public async Task<IReadOnlyList<CandidateLesson>> ListAsync(Guid requestId, int revision, CancellationToken ct)
    {
        return await db.Set<CandidateLesson>()
            .Where(x => x.RequestId == requestId && x.RequestRevision == revision)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<CandidateLessonParticipant>> ListParticipantsAsync(
        Guid candidateLessonId,
        CancellationToken ct
    )
    {
        return await db.Set<CandidateLessonParticipant>()
            .Where(x => x.CandidateLessonId == candidateLessonId)
            .ToArrayAsync(ct);
    }

    public void Add(CandidateLesson candidate)
    {
        db.Add(candidate);
    }

    public void AddParticipant(CandidateLessonParticipant participant)
    {
        db.Add(participant);
    }

    public void AddSeries(RecurringLessonSeries series)
    {
        db.Add(series);
    }
}
