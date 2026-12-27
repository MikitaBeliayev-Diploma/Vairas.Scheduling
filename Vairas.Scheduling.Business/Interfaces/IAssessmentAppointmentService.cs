namespace Vairas.Scheduling.Business.Interfaces;

public interface IAssessmentAppointmentService
{
    Task<AssessmentAppointmentDto> CreateAsync(
        CreateAssessmentAppointmentCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<AssessmentAppointmentDetailDto[]> ListAsync(
        Guid school,
        Guid enrollment,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<AssessmentAppointmentDto> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<AssessmentAppointmentDto> CancelAsync(
        Guid school,
        Guid id,
        CancelLessonCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );
}
