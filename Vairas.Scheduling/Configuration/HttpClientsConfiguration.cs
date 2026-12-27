namespace Vairas.Scheduling.Configuration;

public static class HttpClientsConfiguration
{
    /// <summary>
    /// Registers the clients of the other Vairas services. They share one named HTTP client, so the timeout and the
    /// correlation header are set once.
    /// </summary>
    public static IServiceCollection AddDependencyHttpClients(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddTransient<DependencyCorrelationHandler>();
        services
            .AddHttpClient(IntegrationConstants.DependenciesClientName, client =>
                client.Timeout = IntegrationConstants.DependencyTimeout
            )
            .AddHttpMessageHandler<DependencyCorrelationHandler>();
        services.AddSingleton<IWorkloadTokenProvider, WorkloadTokenProvider>();
        services.AddScoped<IDependencyClient, DependencyClient>();
        services.AddScoped<ISchoolManagementClient, SchoolManagementClient>();
        services.AddScoped<IVehicleManagementClient, VehicleManagementClient>();
        services.AddScoped<ILearningTrackingClient, LearningTrackingClient>();
        services.AddScoped<IChatBackendClient, ChatBackendClient>();
        services.AddScoped<IUserManagementClient, UserManagementClient>();
        return services;
    }
}
