namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class AssessmentAppointmentRepository(SchedulingDbContext db) : IAssessmentAppointmentRepository
{
    public Task<AssessmentAppointment?> FindAsync(Guid schoolId, Guid appointmentId, CancellationToken ct)
    {
        return db.AssessmentAppointments.SingleOrDefaultAsync(x => x.Id == appointmentId && x.SchoolId == schoolId, ct);
    }

    public Task<AssessmentAppointment?> FindScheduledEndingAfterAsync(
        Guid schoolId,
        Guid appointmentId,
        DateTimeOffset moment,
        CancellationToken ct
    )
    {
        return db.AssessmentAppointments.SingleOrDefaultAsync(
            x =>
                x.Id == appointmentId
                && x.SchoolId == schoolId
                && x.Status == LessonStatus.Scheduled
                && x.EndsAt > moment,
            ct
        );
    }

    public Task<bool> AnyScheduledInBranchEndingAfterAsync(
        Guid schoolId,
        Guid branchId,
        DateTimeOffset moment,
        CancellationToken ct
    )
    {
        return db.AssessmentAppointments.AnyAsync(
            x =>
                x.SchoolId == schoolId
                && x.BranchId == branchId
                && x.Status == LessonStatus.Scheduled
                && x.EndsAt > moment,
            ct
        );
    }

    public async Task<IReadOnlyList<AssessmentAppointment>> ListOfEnrollmentAsync(
        Guid schoolId,
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        return await db
            .AssessmentAppointments.Where(x => x.SchoolId == schoolId && x.EnrollmentId == enrollmentId)
            .ToArrayAsync(ct);
    }

    public void Add(AssessmentAppointment appointment)
    {
        db.Add(appointment);
    }
}
