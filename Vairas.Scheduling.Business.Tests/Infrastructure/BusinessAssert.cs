namespace Vairas.Scheduling.Business.Tests.Infrastructure;

/// <summary>Assertions on application errors by category; the HTTP status is derived exactly as the API layer maps it.</summary>
public static class BusinessAssert
{
    public static VairasBaseException ThrowsBusinessAsync(Func<Task> action) =>
        NUnit.Framework.Assert.CatchAsync<VairasBaseException>(async () => await action())!;

    public static VairasBaseException ThrowsBusiness(Action action) =>
        NUnit.Framework.Assert.Catch<VairasBaseException>(() => action())!;

    public static int HttpStatus(this VairasBaseException exception) =>
        exception switch
        {
            BadRequestException => 400,
            UnauthorizedException => 401,
            ForbiddenException => 403,
            NotFoundException => 404,
            ConflictException => 409,
            UnprocessableEntityException => 422,
            ServiceUnavailableException => 503,
            OperationPendingException => 202,
            _ => 500,
        };
}
