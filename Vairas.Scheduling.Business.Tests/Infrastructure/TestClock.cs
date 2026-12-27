namespace Vairas.Scheduling.Business.Tests.Infrastructure;

public sealed class TestClock : TimeProvider
{
    public DateTimeOffset Now { get; set; } = DateTimeOffset.Parse("2030-01-10T14:00:00Z");

    public override DateTimeOffset GetUtcNow() => Now;
}
