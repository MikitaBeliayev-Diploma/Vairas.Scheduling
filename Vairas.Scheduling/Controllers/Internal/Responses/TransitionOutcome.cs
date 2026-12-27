namespace Vairas.Scheduling.Controllers.Internal.Responses;

/// <summary>Durable coordination receipt under one School operation identity.</summary>
public sealed record TransitionOutcome(Guid OperationId, Guid SchoolId, string Status, long Revision);
