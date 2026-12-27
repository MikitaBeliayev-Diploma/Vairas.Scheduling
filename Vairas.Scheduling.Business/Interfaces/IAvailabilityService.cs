namespace Vairas.Scheduling.Business.Interfaces;

public interface IAvailabilityService
{
    Task<AvailabilityResponse> GetAsync(
        CreateLessonRequest template,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    );
}
