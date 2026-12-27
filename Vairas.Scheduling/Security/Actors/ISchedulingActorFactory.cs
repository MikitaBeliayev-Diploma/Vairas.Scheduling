namespace Vairas.Scheduling.Security.Actors;

public interface ISchedulingActorFactory
{
    Task<SchedulingActor> CreateAsync(HttpContext http, CancellationToken ct);
}
