namespace Vairas.Scheduling.Security.Authorization;

public sealed class SchedulingEntryAuthorizationHandler(IOptions<JwtOptions> settings)
    : AuthorizationHandler<SchedulingEntryRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SchedulingEntryRequirement requirement
    )
    {
        if (context.Resource is not HttpContext http)
        {
            return;
        }

        if (!http.IsInternalRoute())
        {
            if ((await http.AuthenticateAsync(SecurityConstants.UserScheme)).Succeeded)
            {
                context.Succeed(requirement);
            }

            return;
        }
        var result = await http.AuthenticateAsync(SecurityConstants.WorkloadScheme);
        if (!result.Succeeded || result.Principal is null)
        {
            return;
        }

        var client = result.Principal.FindFirstValue(SecurityConstants.SubjectClaim);
        var required = requirement.Scope ?? AuthorizationPolicies.SourceRead;
        var scopes = result
            .Principal.FindAll(SecurityConstants.ScopeClaim)
            .SelectMany(x => x.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (
            client is not null
            && settings.Value.WorkloadClients.TryGetValue(client, out var allowed)
            && allowed.Contains(required, StringComparer.Ordinal)
            && scopes.Contains(required, StringComparer.Ordinal)
        )
        {
            context.Succeed(requirement);
        }
    }
}
