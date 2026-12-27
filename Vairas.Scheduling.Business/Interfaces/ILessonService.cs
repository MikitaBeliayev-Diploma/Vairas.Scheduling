namespace Vairas.Scheduling.Business.Interfaces;

public interface ILessonService
{
    Task<LessonDto> CreateAsync(
        CreateLessonCommand request,
        LessonKind kind,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonDto> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<IReadOnlyList<LessonChangeDto>> ListChangesAsync(
        Guid school,
        Guid id,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonDto> RescheduleAsync(
        Guid school,
        Guid id,
        RescheduleLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonDto> CancelAsync(
        Guid school,
        Guid id,
        CancelLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonDto> CompleteAsync(
        Guid school,
        Guid id,
        CompleteLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonDto> CorrectAsync(
        Guid school,
        Guid id,
        CorrectLessonIntervalCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<TrainingSourceDto> GetTrainingSourceAsync(Guid school, Guid id, CancellationToken ct);

    Task<IReadOnlyList<LessonDto>> ListMineAsync(
        Guid school,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<IReadOnlyList<LessonDto>> ListOfSchoolAsync(
        Guid school,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    );
}
