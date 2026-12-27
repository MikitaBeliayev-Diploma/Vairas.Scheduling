using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using NUnit.Framework;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Middleware;
using Vairas.Scheduling.Persistence;

namespace Vairas.Scheduling.Tests;

[TestFixture, Category("Unit")]
public sealed class ExceptionHandlingTests
{
    private static PostgresException Postgres(string sqlState, string? constraint = null) =>
        new("synthetic", "ERROR", "ERROR", sqlState, constraintName: constraint);

    private static async Task<(int Status, string Body)> Handle(
        Exception exception,
        CancellationToken aborted = default,
        string path = "/api/v1/lessons"
    )
    {
        var http = new DefaultHttpContext { RequestAborted = aborted };
        http.Request.Path = path;
        http.Response.Body = new MemoryStream();
        await new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance).TryHandleAsync(
            http,
            exception,
            default
        );
        http.Response.Body.Position = 0;
        return (http.Response.StatusCode, await new StreamReader(http.Response.Body).ReadToEndAsync());
    }

    [TestCaseSource(nameof(Categories))]
    public async Task Each_application_category_maps_to_its_http_status_with_the_existing_code(
        (VairasBaseException Exception, int Status, string Kind) item
    )
    {
        // A service that calls an internal route acts on the code of the reason, so it stays in the code.
        var (status, body) = await Handle(item.Exception, path: "/internal/v1/lessons");
        Assert.That(status, Is.EqualTo(item.Status));
        Assert.That(body, Does.Contain("\"code\":\"" + item.Exception.Reason.Code + "\""));
        Assert.That(body, Does.Not.Contain("\"reason\""));
        // A public route answers the code of the kind and names the reason beside it.
        (status, body) = await Handle(item.Exception);
        Assert.That(status, Is.EqualTo(item.Status));
        Assert.That(body, Does.Contain("\"code\":\"" + item.Kind + "\""));
        Assert.That(body, Does.Contain("\"reason\":\"" + item.Exception.Reason.Code + "\""));
    }

    private static IEnumerable<(VairasBaseException, int, string)> Categories() =>
        [
            (new BadRequestException(FailureReasons.ValidationFailed), 400, "VALIDATION_FAILED"),
            (new UnauthorizedException(FailureReasons.SessionInvalid), 401, "AUTHENTICATION_REQUIRED"),
            (new ForbiddenException(FailureReasons.AccessDenied), 403, "ACCESS_DENIED"),
            (new NotFoundException(FailureReasons.NotFound), 404, "NOT_FOUND"),
            (new ConflictException(FailureReasons.RevisionConflict), 409, "RESOURCE_CONFLICT"),
            (new UnprocessableEntityException(FailureReasons.AssessmentNotReady), 422, "BUSINESS_RULE_REJECTED"),
            (new ServiceUnavailableException(FailureReasons.DependencyUnavailable), 503, "DEPENDENCY_UNAVAILABLE"),
            (new OperationPendingException(FailureReasons.ReconciliationPending), 202, "OPERATION_PENDING"),
        ];

    [Test]
    public async Task Unexpected_failures_are_a_generic_500_without_internal_details()
    {
        var (status, body) = await Handle(
            new DbUpdateException("secret-connection-detail", Postgres("23514", "operation_resolution_time"))
        );
        Assert.That(status, Is.EqualTo(500));
        Assert.That(body, Does.Contain("INTERNAL_ERROR"));
        Assert.That(
            body,
            Does.Not.Contain("secret-connection-detail")
                .And.Not.Contain("operation_resolution_time")
                .And.Not.Contain("23514")
        );
    }

    [Test]
    public async Task A_canceled_request_is_not_reported_as_a_server_error()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var (status, body) = await Handle(new OperationCanceledException(), source.Token);
        Assert.That(body, Is.Empty);
        Assert.That(status, Is.Not.EqualTo(500));
    }
}
