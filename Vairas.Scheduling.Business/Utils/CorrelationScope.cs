namespace Vairas.Scheduling.Business.Utils;

/// <summary>
/// The correlation ID of the request or integration message being handled. Events written to the outbox copy it, so a
/// subscriber sees the same ID the caller supplied in <c>X-Correlation-ID</c>.
/// </summary>
public static class CorrelationScope
{
    private static readonly AsyncLocal<string?> Value = new();
    public static string? Current => Value.Value;

    public static IDisposable Begin(string? correlationId)
    {
        var previous = Value.Value;
        Value.Value =
            string.IsNullOrWhiteSpace(correlationId) ? null
            : correlationId.Length > 128 ? correlationId[..128]
            : correlationId;
        return new Restore(previous);
    }

    private sealed class Restore(string? previous) : IDisposable
    {
        public void Dispose() => Value.Value = previous;
    }
}
