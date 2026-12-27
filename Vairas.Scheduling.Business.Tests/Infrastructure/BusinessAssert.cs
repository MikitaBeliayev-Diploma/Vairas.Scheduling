using Vairas.Scheduling.Business;

namespace Vairas.Scheduling.Tests;

/// <summary>Assertions on application errors by category; the HTTP status is derived exactly as the API layer maps it.</summary>
internal static class Business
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
