namespace Vairas.Scheduling.Integrations;

public sealed class WorkloadTokenProvider(
    IHttpClientFactory factory,
    IOptions<DependencyOptions> settings,
    TimeProvider clock
) : IWorkloadTokenProvider, IDisposable
{
    private readonly DependencyOptions options = settings.Value;
    private readonly SemaphoreSlim gate = new(1, 1);
    private string? token;
    private DateTimeOffset expires;

    public async Task<string> GetAsync(CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            if (token is not null && expires > clock.GetUtcNow().AddSeconds(IntegrationConstants.TokenRenewalSeconds))
            {
                return token;
            }

            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                new Uri(new Uri(options.AuthBaseUrl), IntegrationConstants.TokenPath)
            )
            {
                Content = new FormUrlEncodedContent(
                    new Dictionary<string, string>
                    {
                        ["grant_type"] = "client_credentials",
                        ["client_id"] = options.ClientId,
                        ["client_secret"] = options.ClientSecret,
                        ["scope"] = options.Scope,
                    }
                ),
            };
            using var response = await factory
                .CreateClient(IntegrationConstants.DependenciesClientName)
                .SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
            }

            var value = await response.Content.ReadFromJsonAsync<WorkloadTokenResponse>(ct);
            if (
                value is null
                || string.IsNullOrWhiteSpace(value.AccessToken)
                || value.TokenType != SecurityConstants.BearerScheme
                || value.ExpiresIn <= IntegrationConstants.TokenRenewalSeconds
            )
            {
                throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
            }

            token = value.AccessToken;
            expires = clock
                .GetUtcNow()
                .AddSeconds(Math.Min(value.ExpiresIn, IntegrationConstants.TokenMaxLifetimeSeconds));
            return token;
        }
        catch (Exception e)
            when (e is HttpRequestException or JsonException
                || e is OperationCanceledException && !ct.IsCancellationRequested
            )
        {
            throw new ServiceUnavailableException(FailureReasons.DependencyUnavailable);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose()
    {
        gate.Dispose();
    }
}
