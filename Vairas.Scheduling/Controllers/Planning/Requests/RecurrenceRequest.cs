namespace Vairas.Scheduling.Controllers.Planning.Requests;

/// <summary>Daily or weekly local series expanded into concrete candidates.</summary>
public sealed record RecurrenceRequest(
    RecurrenceFrequency Frequency,
    int Interval,
    int[] Weekdays,
    TimeOnly LocalStartTime,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    int? OccurrenceCount,
    Guid DemandId
);
