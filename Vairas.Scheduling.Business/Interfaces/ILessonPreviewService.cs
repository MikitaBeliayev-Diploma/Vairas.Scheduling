namespace Vairas.Scheduling.Business.Interfaces;

public interface ILessonPreviewService
{
    Task<LessonPreviewDto> BookingPreviewAsync(
        CreateLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<LessonPreviewDto> ReschedulingPreviewAsync(
        Guid school,
        Guid lesson,
        RescheduleLessonCommand request,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task VerifyConfirmedAsync(LessonAction action, SchedulingActor actor, CancellationToken ct);
}
