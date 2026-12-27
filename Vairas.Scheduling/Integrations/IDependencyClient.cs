namespace Vairas.Scheduling.Integrations;

public interface IDependencyClient
{
    Task<T> SendAsync<T>(string origin, string route, object? body, string? userToken, CancellationToken ct);
}
