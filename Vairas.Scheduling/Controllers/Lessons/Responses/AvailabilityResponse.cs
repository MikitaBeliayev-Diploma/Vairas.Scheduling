namespace Vairas.Scheduling.Controllers.Lessons.Responses;

/// <summary>Bounded provisional slots, without reservations.</summary>
public sealed record AvailabilityResponse(Guid SchoolId, IReadOnlyList<TimeWindow> Slots);
