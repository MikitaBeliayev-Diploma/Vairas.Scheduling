namespace Vairas.Scheduling.Business.Models;

/// <summary>Half-open UTC interval.</summary>
public sealed record TimeInterval(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
