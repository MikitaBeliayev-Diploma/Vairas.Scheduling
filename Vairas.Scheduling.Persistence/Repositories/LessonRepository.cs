namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class LessonRepository(SchedulingDbContext db) : ILessonRepository
{
    public Task<Lesson?> FindAsync(Guid schoolId, Guid lessonId, CancellationToken ct)
    {
        return db.Set<Lesson>().SingleOrDefaultAsync(x => x.Id == lessonId && x.SchoolId == schoolId, ct);
    }

    public Task<Lesson?> FindScheduledEndingAfterAsync(
        Guid schoolId,
        Guid lessonId,
        DateTimeOffset moment,
        CancellationToken ct
    )
    {
        return db.Set<Lesson>()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == lessonId
                    && x.SchoolId == schoolId
                    && x.Status == LessonStatus.Scheduled
                    && x.EndsAt > moment,
                ct
            );
    }

    public async Task<IReadOnlyList<Lesson>> ListScheduledEndingAfterAsync(
        Guid schoolId,
        DateTimeOffset moment,
        CancellationToken ct
    )
    {
        return await db.Set<Lesson>()
            .Where(x => x.SchoolId == schoolId && x.Status == LessonStatus.Scheduled && x.EndsAt > moment)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<Lesson>> ListNotCancelledAsync(
        Guid schoolId,
        IReadOnlyCollection<Guid> enrollmentIds,
        IReadOnlyCollection<Guid> groupIds,
        CancellationToken ct
    )
    {
        return await db.Set<Lesson>()
            .Where(x =>
                x.SchoolId == schoolId
                && x.Status != LessonStatus.Cancelled
                && (
                    x.EnrollmentId != null && enrollmentIds.Contains(x.EnrollmentId.Value)
                    || x.GroupId != null && groupIds.Contains(x.GroupId.Value)
                )
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<Lesson>> ListOverlappingAsync(
        Guid schoolId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct
    )
    {
        return await db.Set<Lesson>()
            .Where(x => x.SchoolId == schoolId && x.StartsAt < to && x.EndsAt > from)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<Lesson>> ListOverlappingOfPersonAsync(
        Guid schoolId,
        DateTimeOffset from,
        DateTimeOffset to,
        Guid? teacherId,
        Guid? studentId,
        IReadOnlyCollection<Guid> groupLessonIds,
        CancellationToken ct
    )
    {
        return await db.Set<Lesson>()
            .Where(x =>
                x.SchoolId == schoolId
                && x.StartsAt < to
                && x.EndsAt > from
                && (
                    teacherId != null && x.TeacherId == teacherId
                    || studentId != null && (x.StudentId == studentId || groupLessonIds.Contains(x.Id))
                )
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<LessonParticipant>> ListParticipantsAsync(Guid lessonId, CancellationToken ct)
    {
        return await db.Set<LessonParticipant>().Where(x => x.LessonId == lessonId).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<LessonParticipant>> ListActiveParticipantsAsync(Guid lessonId, CancellationToken ct)
    {
        return await db.Set<LessonParticipant>().Where(x => x.LessonId == lessonId && x.IsActive).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<LessonParticipant>> ListActiveParticipationsAsync(
        Guid studentId,
        CancellationToken ct
    )
    {
        return await db.Set<LessonParticipant>().Where(x => x.StudentId == studentId && x.IsActive).ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<LessonChange>> ListChangesAsync(Guid schoolId, Guid lessonId, CancellationToken ct)
    {
        return await db.Set<LessonChange>()
            .Where(x => x.SchoolId == schoolId && x.LessonId == lessonId)
            .ToArrayAsync(ct);
    }

    public void Add(Lesson lesson)
    {
        db.Add(lesson);
    }

    public void AddParticipant(LessonParticipant participant)
    {
        db.Add(participant);
    }

    public void AddChange(LessonChange change)
    {
        db.Add(change);
    }
}
