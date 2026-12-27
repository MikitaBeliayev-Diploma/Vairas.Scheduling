using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Vairas.Scheduling.Business;
using Vairas.Scheduling.Configuration.Options;
using Vairas.Scheduling.Middleware;

namespace Vairas.Scheduling.Integrations;

public sealed class DependencyTransport(
    IHttpClientFactory factory,
    IWorkloadTokens tokens,
    IHttpContextAccessor accessor
) : IDependencyTransport
{
    public async Task<T> SendAsync<T>(
        string origin,
        string route,
        object? body,
        string? userToken,
        CancellationToken ct
    )
    {
        try
        {
            using var request = new HttpRequestMessage(
                body is null ? HttpMethod.Get : HttpMethod.Post,
                new Uri(new Uri(origin), route)
            );
            if (body is not null)
            {
                request.Content = JsonContent.Create(body);
            }

            request.Headers.Authorization = new AuthenticationHeaderValue(
                "Bearer",
                userToken ?? await tokens.GetAsync(ct)
            );
            if (accessor.HttpContext is HttpContext http)
            {
                request.Headers.Add("X-Correlation-ID", CorrelationMiddleware.Id(http));
            }

            using var response = await factory.CreateClient("dependencies").SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                throw new NotFoundException(FailureReasons.NotFound);
            }

            if (response.StatusCode == HttpStatusCode.Forbidden)
            {
                throw new ForbiddenException(FailureReasons.AccessDenied);
            }

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                if (userToken is not null)
                {
                    throw new UnauthorizedException(FailureReasons.SessionInvalid);
                }

                throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
            }
            // A business refusal of the owning service (400, 409, 422) is a definite answer, not an outage: its stable code
            // is kept so the person is told why. Owner codes never identify another school's data.
            if ((int)response.StatusCode is 400 or 409 or 422 && await RefusalCode(response, ct) is { } code)
            {
                throw response.StatusCode == HttpStatusCode.Conflict
                    ? new ConflictException(FailureReasons.ReportedByOwner(code))
                    : new UnprocessableEntityException(FailureReasons.ReportedByOwner(code));
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
            }

            return await response.Content.ReadFromJsonAsync<T>(
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
                {
                    Converters = { new JsonStringEnumConverter() },
                },
                ct
            ) ?? throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }
        catch (Exception e)
            when (e is HttpRequestException or JsonException
                || e is OperationCanceledException && !ct.IsCancellationRequested
            )
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }
    }

    private static async Task<string?> RefusalCode(HttpResponseMessage response, CancellationToken ct)
    {
        try
        {
            var text = await response.Content.ReadAsStringAsync(ct);
            if (text.Length > 4096)
            {
                return null;
            }

            using var problem = JsonDocument.Parse(text);
            return
                problem.RootElement.ValueKind == JsonValueKind.Object
                && problem.RootElement.TryGetProperty("code", out var code)
                && code.ValueKind == JsonValueKind.String
                && System.Text.RegularExpressions.Regex.IsMatch(code.GetString()!, "^[A-Z][A-Z_]{2,63}$")
                ? code.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
