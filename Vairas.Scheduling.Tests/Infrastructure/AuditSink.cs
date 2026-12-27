namespace Vairas.Scheduling.Tests.Infrastructure;

/// <summary>Restricted audit capture: only the audit category is retained.</summary>
public sealed class AuditSink : ILoggerProvider
{
    public sealed record Entry(
        EventId Event,
        LogLevel Level,
        string Message,
        IReadOnlyDictionary<string, string?> Fields
    );

    public readonly ConcurrentQueue<Entry> Entries = new();

    public ILogger CreateLogger(string category) => new Sink(this, category);

    public void Dispose() { }

    private sealed class Sink(AuditSink owner, string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel level) => true;

        public void Log<TState>(
            LogLevel level,
            EventId id,
            TState state,
            Exception? error,
            Func<TState, Exception?, string> format
        )
        {
            if (category != AvailabilityAudit.Category)
            {
                return;
            }

            var fields = (state as IEnumerable<KeyValuePair<string, object?>> ?? []).ToDictionary(
                x => x.Key,
                x => x.Value?.ToString()
            );
            owner.Entries.Enqueue(new(id, level, format(state, error), fields));
        }
    }
}
