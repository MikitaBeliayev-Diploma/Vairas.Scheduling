namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>Lessons with their participants and the history of their changes.</summary>
public interface ILessonRepository
{
    Task<Lesson?> FindAsync(Guid schoolId, Guid lessonId, CancellationToken ct);

    /// <summary>The lesson if it is still scheduled and ends after the moment.</summary>
    Task<Lesson?> FindScheduledEndingAfterAsync(
        Guid schoolId,
        Guid lessonId,
        DateTimeOffset moment,
        CancellationToken ct
    );

    Task<IReadOnlyList<Lesson>> ListScheduledEndingAfterAsync(
        Guid schoolId,
        DateTimeOffset moment,
        CancellationToken ct
    );

    /// <summary>The lessons of the enrollments and of the groups that were not cancelled.</summary>
    Task<IReadOnlyList<Lesson>> ListNotCancelledAsync(
        Guid schoolId,
        IReadOnlyCollection<Guid> enrollmentIds,
        IReadOnlyCollection<Guid> groupIds,
        CancellationToken ct
    );

    /// <summary>Every lesson of the school that overlaps the period.</summary>
    Task<IReadOnlyList<Lesson>> ListOverlappingAsync(
        Guid schoolId,
        DateTimeOffset from,
        DateTimeOffset to,
        CancellationToken ct
    );

    /// <summary>
    /// The lessons overlapping the period that the teacher gives, the student takes alone, or that are among the
    /// lessons the student takes with a group.
    /// </summary>
    Task<IReadOnlyList<Lesson>> ListOverlappingOfPersonAsync(
        Guid schoolId,
        DateTimeOffset from,
        DateTimeOffset to,
        Guid? teacherId,
        Guid? studentId,
        IReadOnlyCollection<Guid> groupLessonIds,
        CancellationToken ct
    );

    /// <summary>Every participant the lesson ever had, the ones who left the group included.</summary>
    Task<IReadOnlyList<LessonParticipant>> ListParticipantsAsync(Guid lessonId, CancellationToken ct);

    Task<IReadOnlyList<LessonParticipant>> ListActiveParticipantsAsync(Guid lessonId, CancellationToken ct);

    /// <summary>The group lessons the student currently takes part in.</summary>
    Task<IReadOnlyList<LessonParticipant>> ListActiveParticipationsAsync(Guid studentId, CancellationToken ct);

    Task<IReadOnlyList<LessonChange>> ListChangesAsync(Guid schoolId, Guid lessonId, CancellationToken ct);

    void Add(Lesson lesson);

    void AddParticipant(LessonParticipant participant);

    void AddChange(LessonChange change);
}
