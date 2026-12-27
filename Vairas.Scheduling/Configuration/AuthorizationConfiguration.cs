namespace Vairas.Scheduling.Configuration;

public static class AuthorizationConfiguration
{
    /// <summary>One policy for the people who sign in and one for each scope a workload may be granted.</summary>
    public static IServiceCollection AddEntryAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AuthorizationPolicies.SchedulingEntry, policy =>
                policy.AddRequirements(new SchedulingEntryRequirement())
            );
            foreach (var scope in AuthorizationPolicies.WorkloadScopes)
            {
                options.AddPolicy(scope, policy => policy.AddRequirements(new SchedulingEntryRequirement(scope)));
            }
        });
        services.AddScoped<IAuthorizationHandler, SchedulingEntryAuthorizationHandler>();
        return services;
    }
}
