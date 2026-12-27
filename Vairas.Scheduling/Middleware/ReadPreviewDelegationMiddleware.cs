namespace Vairas.Scheduling.Middleware;

/// <summary>
/// Limits a request made on behalf of a user by the assistant to the read operations the shared ReadPreviewV1 policy
/// allows for this service. Runs after authentication, because the policy reads the token, and before authorization.
/// </summary>
public sealed class ReadPreviewDelegationMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        return ReadPreviewDelegation.EnforceAsync(http, next, SecurityConstants.DelegationServiceName);
    }
}
