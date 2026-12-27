using System.Diagnostics;

namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchedulingRequestService
{
    Task<SchedulingRequestDto> DraftAsync(
        Guid? id,
        SchedulingRequestInputs request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<SchedulingRequestInputs> GetInputsAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<SchedulingRequestPageDto> ListAsync(
        Guid school,
        int offset,
        int limit,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<SchedulingRequestDto> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<SchedulingRequestDto> SubmitAsync(
        Guid school,
        Guid id,
        RequestRevisionCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<ScheduleProposalDto> GenerateAsync(
        Guid school,
        Guid id,
        RequestRevisionCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<ScheduleProposalDto> GetProposalAsync(
        Guid school,
        Guid id,
        int revision,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<SchedulingOperationDto> ConfirmAsync(
        Guid school,
        Guid id,
        RequestRevisionCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );
}
