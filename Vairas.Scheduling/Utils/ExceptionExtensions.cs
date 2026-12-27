namespace Vairas.Scheduling.Utils;

/// <summary>What an expected refusal means over HTTP: one status and one code per exception type.</summary>
public static class ExceptionExtensions
{
    public static int ToStatusCode(this VairasBaseException exception)
    {
        return exception switch
        {
            BadRequestException => StatusCodes.Status400BadRequest,
            UnauthorizedException => StatusCodes.Status401Unauthorized,
            ForbiddenException => StatusCodes.Status403Forbidden,
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            UnprocessableEntityException => StatusCodes.Status422UnprocessableEntity,
            ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
            OperationPendingException => StatusCodes.Status202Accepted,
            _ => StatusCodes.Status500InternalServerError,
        };
    }

    public static string ToErrorCode(this VairasBaseException exception)
    {
        return exception switch
        {
            BadRequestException => ApiErrorCodes.ValidationFailed,
            UnauthorizedException => ApiErrorCodes.AuthenticationRequired,
            ForbiddenException => ApiErrorCodes.AccessDenied,
            NotFoundException => ApiErrorCodes.NotFound,
            ConflictException => ApiErrorCodes.ResourceConflict,
            UnprocessableEntityException => ApiErrorCodes.BusinessRuleRejected,
            ServiceUnavailableException => ApiErrorCodes.DependencyUnavailable,
            OperationPendingException => ApiErrorCodes.OperationPending,
            _ => ApiErrorCodes.InternalError,
        };
    }
}
