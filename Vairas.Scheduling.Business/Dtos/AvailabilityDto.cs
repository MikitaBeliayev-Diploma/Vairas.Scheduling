namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Bounded provisional slots, without reservations.</summary>
public sealed record AvailabilityDto(Guid SchoolId, IReadOnlyList<TimeInterval> Slots);
