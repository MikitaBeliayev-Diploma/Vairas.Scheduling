namespace Vairas.Scheduling.Business.Utils;

/// <summary>Ends a correlation scope: the ID that was current before it becomes current again.</summary>
internal sealed class CorrelationRestore(string? previous) : IDisposable
{
    public void Dispose()
    {
        CorrelationScope.Reset(previous);
    }
}
