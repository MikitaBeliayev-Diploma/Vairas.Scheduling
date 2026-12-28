namespace Vairas.Scheduling.Business.Interfaces;

public interface IAssessmentAppointmentRepository
{
    Task<AssessmentAppointment?> FindAsync(Guid schoolId, Guid appointmentId, CancellationToken ct);

    /// <summary>The appointment if it is still scheduled and ends after the moment.</summary>
    Task<AssessmentAppointment?> FindScheduledEndingAfterAsync(
        Guid schoolId,
        Guid appointmentId,
        DateTimeOffset moment,
        CancellationToken ct
    );

    /// <summary>Whether the branch still has a scheduled appointment that ends after the moment.</summary>
    Task<bool> AnyScheduledInBranchEndingAfterAsync(
        Guid schoolId,
        Guid branchId,
        DateTimeOffset moment,
        CancellationToken ct
    );

    Task<IReadOnlyList<AssessmentAppointment>> ListOfEnrollmentAsync(
        Guid schoolId,
        Guid enrollmentId,
        CancellationToken ct
    );

    void Add(AssessmentAppointment appointment);
}
