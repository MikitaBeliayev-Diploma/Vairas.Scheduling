namespace Vairas.Scheduling.Business.Dtos;

/// <summary>A bounded page of authorized school scheduling requests.</summary>
public sealed record SchedulingRequestPageDto(SchedulingRequestListItemDto[] Items, int? NextOffset);
