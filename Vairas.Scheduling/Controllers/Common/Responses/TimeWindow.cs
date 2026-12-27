namespace Vairas.Scheduling.Controllers.Common.Responses;

/// <summary>Half-open UTC interval.</summary>
public sealed record TimeWindow(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
