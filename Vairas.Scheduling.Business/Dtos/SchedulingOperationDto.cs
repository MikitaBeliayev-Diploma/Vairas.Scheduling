namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Reconciliation result under the original operation identity.</summary>
public sealed record SchedulingOperationDto(
    Guid OperationId,
    OperationStatus Status,
    IReadOnlyList<Guid> LessonIds,
    string? Code
);
