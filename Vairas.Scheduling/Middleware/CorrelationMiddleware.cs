namespace Vairas.Scheduling.Middleware;

public sealed class CorrelationMiddleware(RequestDelegate next)
{
    public static string Id(HttpContext http)
    {
        return (string?)http.Items["CorrelationId"] ?? http.TraceIdentifier;
    }

    public async Task InvokeAsync(HttpContext http, ILogger<CorrelationMiddleware> logger)
    {
        var supplied = http.Request.Headers[ApiConstants.CorrelationIdHeader].ToString();
        var id =
            supplied.Length is > 0 and <= 128
            && supplied.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')
                ? supplied
                : Guid.NewGuid().ToString("D");
        http.Items["CorrelationId"] = id;
        http.Response.Headers[ApiConstants.CorrelationIdHeader] = id;
        http.Response.Headers.CacheControl = "no-store";
        using (CorrelationScope.Begin(id))
        using (logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await next(http);
        }
    }
}
