namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Stable sorted current allocation basis.</summary>
public sealed record LearningAllocationsDto(Guid SchoolId, long Revision, LearningAllocationDto[] Items);
