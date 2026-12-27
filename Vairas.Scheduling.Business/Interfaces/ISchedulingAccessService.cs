namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchedulingAccessService
{
    void RequireFresh(SchedulingActor actor);

    Task<SchoolSnapshot> AuthorizeLessonAsync(
        CreateLessonRequest request,
        LessonKind kind,
        SchedulingActor actor,
        CancellationToken ct,
        bool requireVehicle = true,
        bool allocating = true
    );

    Task<SchoolSnapshot?> FindAdministratorAccessAsync(Guid school, SchedulingActor actor, CancellationToken ct);

    Task<SchoolSnapshot> RequireAdministratorAsync(Guid school, SchedulingActor actor, CancellationToken ct);

    Task RequireNoBarrierAsync(SchoolSnapshot snapshot, CancellationToken ct);
}
