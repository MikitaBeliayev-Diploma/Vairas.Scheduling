namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Durable coordination receipt under one School operation identity.</summary>
public sealed record SchoolTransitionOutcomeDto(Guid OperationId, Guid SchoolId, string Status, long Revision);
