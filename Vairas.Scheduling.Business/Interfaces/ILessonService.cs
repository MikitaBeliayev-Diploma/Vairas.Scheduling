namespace Vairas.Scheduling.Business.Interfaces;

public interface ILessonService
{
    Task<LessonResponse> CreateAsync(
        CreateLessonRequest request,
        LessonKind kind,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonResponse> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<IReadOnlyList<LessonChangeResponse>> ListChangesAsync(
        Guid school,
        Guid id,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonResponse> RescheduleAsync(
        Guid school,
        Guid id,
        RescheduleLessonRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonResponse> CancelAsync(
        Guid school,
        Guid id,
        CancelLessonRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonResponse> CompleteAsync(
        Guid school,
        Guid id,
        CompleteLessonRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonResponse> CorrectAsync(
        Guid school,
        Guid id,
        CorrectIntervalRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<TrainingSourceResponse> GetTrainingSourceAsync(Guid school, Guid id, CancellationToken ct);

    Task<IReadOnlyList<LessonResponse>> ListMineAsync(
        Guid school,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<IReadOnlyList<LessonResponse>> ListOfSchoolAsync(
        Guid school,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    );
}
