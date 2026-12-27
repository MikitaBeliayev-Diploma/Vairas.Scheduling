namespace Vairas.Scheduling.Business.Utils;

/// <summary>
/// What a refused command keeps beside its code so that a repeated call is refused the same way: the status of the
/// kind of the refusal.
/// </summary>
public static class SchedulingErrors
{
    /// <summary>The status stored with the outcome of a refused operation.</summary>
    public static int OutcomeStatus(VairasBaseException exception)
    {
        return exception switch
        {
            BadRequestException => 400,
            UnauthorizedException => 401,
            ForbiddenException => 403,
            NotFoundException => 404,
            ConflictException => 409,
            UnprocessableEntityException => 422,
            ServiceUnavailableException => 503,
            OperationPendingException => 202,
            _ => throw new InvalidOperationException("Unsupported application exception category."),
        };
    }

    /// <summary>Rebuilds the refusal from the status and the code a refused operation kept.</summary>
    public static VairasBaseException FromStatus(int status, string code)
    {
        var reason = FailureReasons.RecordedRejection(code);
        return status switch
        {
            400 => new BadRequestException(reason),
            401 => new UnauthorizedException(reason),
            403 => new ForbiddenException(reason),
            404 => new NotFoundException(reason),
            409 => new ConflictException(reason),
            422 => new UnprocessableEntityException(reason),
            503 => new ServiceUnavailableException(reason),
            202 => new OperationPendingException(reason),
            _ => throw new InvalidOperationException("A persisted outcome carries an unsupported status."),
        };
    }
}
