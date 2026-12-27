namespace Vairas.Scheduling.Business.Interfaces;

public interface IAssessmentAppointmentService
{
    Task<AssessmentResponse> CreateAsync(
        AssessmentRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<AssessmentAppointmentDetail[]> ListAsync(
        Guid school,
        Guid enrollment,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<AssessmentResponse> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<AssessmentResponse> CancelAsync(
        Guid school,
        Guid id,
        CancelLessonRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );
}
