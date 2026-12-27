namespace Vairas.Scheduling.Integrations;

/// <summary>Propagates the normalized current request ID, including OAuth token requests.</summary>
public sealed class DependencyCorrelationHandler(IHttpContextAccessor contexts) : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        // Factory handlers are pooled; resolve the current context only when sending.
        // Replace stale request headers without modifying shared DefaultRequestHeaders.
        request.Headers.Remove(ApiConstants.CorrelationIdHeader);
        if (contexts.HttpContext is { } context)
        {
            request.Headers.TryAddWithoutValidation(
                ApiConstants.CorrelationIdHeader,
                CorrelationMiddleware.Id(context)
            );
        }

        return base.SendAsync(request, ct);
    }
}
