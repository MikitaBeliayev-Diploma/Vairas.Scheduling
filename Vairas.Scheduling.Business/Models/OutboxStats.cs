namespace Vairas.Scheduling.Business.Models;

public sealed record OutboxStats(long Pending, double OldestAgeSeconds);
