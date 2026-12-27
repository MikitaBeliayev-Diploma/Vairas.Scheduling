namespace Vairas.Scheduling.Business.Interfaces;

public interface ILessonPlacementService
{
    Task<Lesson> ReadAsync(
        Guid school,
        Guid id,
        CancellationToken ct,
        SchedulingActor? actor = null,
        bool insideTransaction = false
    );

    Task EvaluateAsync(
        Guid school,
        IReadOnlyList<Session> incoming,
        IReadOnlyCollection<Guid> replaced,
        Guid operation,
        CancellationToken ct,
        bool reserving = true
    );

    void Add(Lesson lesson, SchoolSnapshot snapshot, Guid operation, DateTimeOffset now);

    void AddEvent(
        Lesson lesson,
        string type,
        DateTimeOffset now,
        DateTimeOffset? previousStart = null,
        DateTimeOffset? previousEnd = null
    );
}
