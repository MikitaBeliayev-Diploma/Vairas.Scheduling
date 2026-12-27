namespace Vairas.Scheduling.Business.Interfaces;

public interface ILearningIntegrationService
{
    Task<LearningAllocationsDto> AllocationsAsync(ListLearningAllocationsCommand request, CancellationToken ct);
    Task<LearningAppointmentDto> AppointmentAsync(Guid school, Guid appointment, CancellationToken ct);
}
