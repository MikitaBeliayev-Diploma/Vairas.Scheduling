namespace Vairas.Scheduling.Persistence.Repositories;

public sealed class AssessmentAppointmentRepository(SchedulingDbContext db) : IAssessmentAppointmentRepository
{
    public Task<AssessmentAppointment?> FindAsync(Guid schoolId, Guid appointmentId, CancellationToken ct)
    {
        return db.Set<AssessmentAppointment>()
            .SingleOrDefaultAsync(x => x.Id == appointmentId && x.SchoolId == schoolId, ct);
    }

    public Task<AssessmentAppointment?> FindScheduledEndingAfterAsync(
        Guid schoolId,
        Guid appointmentId,
        DateTimeOffset moment,
        CancellationToken ct
    )
    {
        return db.Set<AssessmentAppointment>()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == appointmentId
                    && x.SchoolId == schoolId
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
        return await db.Set<AssessmentAppointment>()
            .Where(x => x.SchoolId == schoolId && x.EnrollmentId == enrollmentId)
            .ToArrayAsync(ct);
    }

    public void Add(AssessmentAppointment appointment)
    {
        db.Add(appointment);
    }
}
