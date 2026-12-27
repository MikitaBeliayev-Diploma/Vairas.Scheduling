namespace Vairas.Scheduling.Business.Interfaces;

public interface ILessonReviewService
{
    Task<DeactivationOutcome> ConsumeUserDeactivatedAsync(UserDeactivatedEvent message, CancellationToken ct);
    Task<LessonReviewDto[]> ListAsync(Guid school, bool includeResolved, SchedulingActor actor, CancellationToken ct);
    Task<LessonReviewDto> ResolveAsync(
        Guid school,
        Guid review,
        ResolveLessonReviewCommand request,
        SchedulingActor actor,
        CancellationToken ct
    );
}
