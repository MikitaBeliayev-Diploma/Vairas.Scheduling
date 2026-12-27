using Microsoft.AspNetCore.Diagnostics;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Persistence;

namespace Vairas.Scheduling.Middleware;

/// <summary>
/// Answers every failure of a request as a problem. A refusal of the service gets the status of its kind and names
/// its reason in the title. The code depends on who asked: a public route answers the code of the kind and the code
/// of the reason beside it, an internal route answers the code of the reason, because the calling service acts on
/// it. Anything else, a failure of the database included, is a 500 without details.
/// </summary>
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception exception, CancellationToken ct)
    {
        // A client that went away is not a server failure; there is nobody to answer.
        if (exception is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request canceled by the client");
            return true;
        }

        var refusal = exception as VairasBaseException;
        var (status, code, title) = refusal is not null
            ? (
                refusal.ToStatusCode(),
                http.IsInternalRoute() ? refusal.Reason.Code : refusal.ToErrorCode(),
                refusal.Message
            )
            : (
                StatusCodes.Status500InternalServerError,
                ApiErrorCodes.InternalError,
                ApiConstants.UnexpectedErrorTitle
            );

        // The whole exception goes to the log; the client only ever sees the status, the code and the title.
        logger.Log(
            status >= StatusCodes.Status500InternalServerError ? LogLevel.Error : LogLevel.Warning,
            exception,
            "Request failed: {Code}, reason {Reason}, correlation {CorrelationId}",
            code,
            refusal?.Reason.Code,
            CorrelationMiddleware.Id(http)
        );
        var failed = http.Features.Get<IExceptionHandlerFeature>();
        if (
            refusal is not null
            && AvailabilityAudit.QueryLimitCodes.Contains(refusal.Reason.Code)
            && AvailabilityAudit.IsAvailability(failed?.Endpoint)
        )
        {
            AvailabilityAudit.Record(http, refusal.Reason.Code, failed?.RouteValues?["schoolId"]);
        }

        await http.WriteProblemAsync(status, code, title, ct, http.IsInternalRoute() ? null : refusal?.Reason.Code);
        return true;
    }
}
