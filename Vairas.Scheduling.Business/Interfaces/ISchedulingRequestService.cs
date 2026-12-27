using System.Diagnostics;

namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchedulingRequestService
{
    Task<RequestResponse> DraftAsync(
        Guid? id,
        DraftInputs request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<DraftInputs> GetInputsAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<RequestPage> ListAsync(Guid school, int offset, int limit, SchedulingActor actor, CancellationToken ct);

    Task<RequestResponse> GetAsync(Guid school, Guid id, SchedulingActor actor, CancellationToken ct);

    Task<RequestResponse> SubmitAsync(
        Guid school,
        Guid id,
        RevisionRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<ProposalResponse> GenerateAsync(
        Guid school,
        Guid id,
        RevisionRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<ProposalResponse> GetProposalAsync(
        Guid school,
        Guid id,
        int revision,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<OperationResponse> ConfirmAsync(
        Guid school,
        Guid id,
        RevisionRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );
}
