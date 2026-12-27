namespace Vairas.Scheduling.Controllers.Common.Responses;

/// <summary>Reconciliation result under the original operation identity.</summary>
public sealed record OperationResponse(
    Guid OperationId,
    OperationStatus Status,
    IReadOnlyList<Guid> LessonIds,
    string? Code
);
