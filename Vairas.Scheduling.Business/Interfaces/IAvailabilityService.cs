namespace Vairas.Scheduling.Business.Interfaces;

public interface IAvailabilityService
{
    Task<AvailabilityDto> GetAsync(
        CreateLessonCommand template,
        DateTimeOffset from,
        DateTimeOffset to,
        SchedulingActor actor,
        CancellationToken ct
    );
}
