namespace Vairas.Scheduling.Controllers.LearningIntegration.Responses;

/// <summary>Stable sorted current allocation basis.</summary>
public sealed record LearningAllocationsResponse(Guid SchoolId, long Revision, LearningAllocation[] Items);
