namespace Vairas.Scheduling.Business.Services;

/// <summary>
/// What an actor may do in a school, as the school itself says: the checks every operation starts with.
/// </summary>
public sealed class SchedulingAccessService(
    ISchoolTransitionRepository schoolTransitionRepository,
    ISchoolManagementClient schoolManagementClient,
    IVehicleManagementClient vehicleManagementClient,
    TimeProvider clock
) : ISchedulingAccessService
{
    public void RequireFresh(SchedulingActor actor)
    {
        SchedulingRules.Fresh(actor, clock.GetUtcNow());
    }

    public async Task<SchoolSnapshot> AuthorizeLessonAsync(
        CreateLessonCommand request,
        LessonKind kind,
        SchedulingActor actor,
        CancellationToken ct,
        bool requireVehicle = true,
        bool allocating = true
    )
    {
        RequireFresh(actor);
        SchedulingRules.Shape(request, kind);
        // The free-text reason is Scheduling-owned; School receives only the exact resource/interval basis.
        var snapshot = await schoolManagementClient.SchoolAsync(request with { Reason = null }, actor, ct, allocating);
        SchedulingRules.Snapshot(snapshot, request, actor, clock.GetUtcNow());
        if (kind == LessonKind.Practical && requireVehicle)
        {
            var vehicle = await vehicleManagementClient.VehicleAsync(request, ct);
            if (
                vehicle.VehicleId != request.VehicleId
                || vehicle.SchoolId != request.SchoolId
                || vehicle.TeacherId != request.TeacherId
                || vehicle.BranchId != request.BranchId
                || vehicle.Category != request.Category
                || vehicle.Revision < 1
                || vehicle.ValidUntil <= clock.GetUtcNow()
                || !vehicle.GateSupported
            )
            {
                throw new ServiceUnavailableException(FailureReasons.VehicleGateRequired);
            }

            if (!vehicle.Eligible)
            {
                throw new ConflictException(FailureReasons.ResourceUnavailable);
            }
        }
        SchedulingRules.Fresh(actor, clock.GetUtcNow());
        return snapshot;
    }

    public async Task<SchoolSnapshot?> FindAdministratorAccessAsync(
        Guid school,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        var access = await schoolManagementClient.AccessAsync(school, actor, ct);
        return
            access.Allowed
            && access.Administrator
            && access.SchoolId == school
            && access.ActingUserId == actor.UserId
            && access.SchoolRevision >= 1
            && access.ValidUntil > clock.GetUtcNow()
            ? access
            : null;
    }

    public async Task<SchoolSnapshot> RequireAdministratorAsync(
        Guid school,
        SchedulingActor actor,
        CancellationToken ct
    )
    {
        RequireFresh(actor);
        SchedulingRules.Id(school);
        var s = await schoolManagementClient.AccessAsync(school, actor, ct);
        if (
            s.SchoolId != school
            || s.ActingUserId != actor.UserId
            || s.SchoolRevision < 1
            || s.ValidUntil <= clock.GetUtcNow()
        )
        {
            throw new ServiceUnavailableException(FailureReasons.InvalidOwnerEvidence);
        }

        if (!s.Allowed || !s.Administrator)
        {
            throw new ForbiddenException(FailureReasons.AccessDenied);
        }

        SchedulingRules.Fresh(actor, clock.GetUtcNow());
        return s;
    }

    public async Task RequireNoBarrierAsync(SchoolSnapshot snapshot, CancellationToken ct)
    {
        var row = await schoolTransitionRepository.FindBarrierAsync(snapshot.SchoolId, ct);
        if (row is not null && (row.PendingOperationId is not null || row.RevisionFloor > snapshot.SchoolRevision))
        {
            throw new ServiceUnavailableException(FailureReasons.EligibilityReconciliationPending);
        }
    }
}
