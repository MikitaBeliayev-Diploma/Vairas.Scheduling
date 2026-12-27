namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class ReservationClaimRepository(SchedulingDbContext db) : IReservationClaimRepository
{
    public async Task<IReadOnlyList<ReservationClaim>> ListActiveOfVehicleEndingAfterAsync(
        Guid vehicleId,
        DateTimeOffset moment,
        CancellationToken ct
    )
    {
        return await db
            .ReservationClaims.Where(x =>
                x.ResourceKind == ResourceKinds.Vehicle
                && x.ResourceKey == vehicleId
                && x.Status == ReservationStatus.Active
                && x.EndsAt > moment
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReservationClaim>> ListActiveEndingAfterAsync(
        Guid schoolId,
        DateTimeOffset moment,
        CancellationToken ct
    )
    {
        return await db
            .ReservationClaims.Where(x =>
                x.SchoolId == schoolId && x.Status == ReservationStatus.Active && x.EndsAt > moment
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReservationClaim>> ListActiveOfLessonAsync(Guid lessonId, CancellationToken ct)
    {
        return await db
            .ReservationClaims.Where(x => x.LessonId == lessonId && x.Status == ReservationStatus.Active)
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReservationClaim>> ListActiveOfLessonStudentsAsync(
        Guid lessonId,
        CancellationToken ct
    )
    {
        return await db
            .ReservationClaims.Where(x =>
                x.LessonId == lessonId
                && x.ResourceKind == ResourceKinds.Student
                && x.Status == ReservationStatus.Active
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReservationClaim>> ListActiveOfLessonByOperationAsync(
        Guid lessonId,
        Guid operationId,
        CancellationToken ct
    )
    {
        return await db
            .ReservationClaims.Where(x =>
                x.LessonId == lessonId && x.OperationId == operationId && x.Status == ReservationStatus.Active
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReservationClaim>> ListActiveOfAppointmentAsync(
        Guid appointmentId,
        CancellationToken ct
    )
    {
        return await db
            .ReservationClaims.Where(x =>
                x.AssessmentAppointmentId == appointmentId && x.Status == ReservationStatus.Active
            )
            .ToArrayAsync(ct);
    }

    public async Task<IReadOnlyList<ReservationClaim>> ListOfLessonsByOperationAsync(
        Guid operationId,
        CancellationToken ct
    )
    {
        return await db
            .ReservationClaims.Where(x => x.OperationId == operationId && x.LessonId != null)
            .ToArrayAsync(ct);
    }

    public void Add(ReservationClaim claim)
    {
        db.Add(claim);
    }
}
