namespace Vairas.Scheduling.Business.Interfaces;

public interface ILearningIntegrationService
{
    Task<LearningAllocationsResponse> AllocationsAsync(LearningAllocationsRequest request, CancellationToken ct);
    Task<LearningAppointmentResponse> AppointmentAsync(Guid school, Guid appointment, CancellationToken ct);
}
