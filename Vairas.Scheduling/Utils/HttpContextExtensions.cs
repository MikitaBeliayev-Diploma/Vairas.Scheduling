using Microsoft.AspNetCore.Mvc;

namespace Vairas.Scheduling.Utils;

public static class HttpContextExtensions
{
    /// <summary>
    /// Writes the problem response every refusal of the service has. The code tells a client what to do; the title
    /// tells the reader what happened. On a public route the code names the kind of the refusal and the reason names
    /// what exactly was refused, so a client that must act on it does not read the sentence in the title.
    /// </summary>
    public static async Task WriteProblemAsync(
        this HttpContext http,
        int status,
        string code,
        string title,
        CancellationToken ct = default,
        string? reason = null
    )
    {
        http.Response.StatusCode = status;
        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Instance = http.Request.Path,
        };
        problem.Extensions[ApiConstants.ProblemCodeField] = code;
        problem.Extensions[ApiConstants.ProblemCorrelationIdField] = CorrelationMiddleware.Id(http);
        if (reason is not null)
        {
            problem.Extensions[ApiConstants.ProblemReasonField] = reason;
        }

        await http.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: ApiConstants.ProblemContentType,
            cancellationToken: ct
        );
    }

    /// <summary>Whether the request came to a route other services call.</summary>
    public static bool IsInternalRoute(this HttpContext http)
    {
        return http.Request.Path.StartsWithSegments(ApiConstants.InternalPathPrefix);
    }
}
