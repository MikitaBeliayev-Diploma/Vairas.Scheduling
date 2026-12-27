using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Models;

/// <summary>Daily or weekly local series expanded into concrete candidates.</summary>
public sealed record LessonRecurrence(
    RecurrenceFrequency Frequency,
    int Interval,
    int[] Weekdays,
    TimeOnly LocalStartTime,
    DateOnly StartsOn,
    DateOnly? EndsOn,
    int? OccurrenceCount,
    Guid DemandId
);
