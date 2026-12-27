namespace Vairas.Scheduling;

public static class DependencyInjection
{
    /// <summary>
    /// Registers everything that belongs to the HTTP host: options, serialization, error handling, the OpenAPI
    /// document, the clients of the other services, the background workers, authentication and authorization, health
    /// checks, the limit of availability queries and telemetry. Each concern keeps its own *Configuration class in
    /// <c>Configuration/</c>.
    /// </summary>
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ISchedulingActorFactory, SchedulingActorFactory>();
        return services
            .AddSchedulingOptions(configuration)
            .AddStrictJsonSerialization()
            .AddExceptionHandling()
            .AddOpenApiDocument()
            .AddDependencyHttpClients()
            .AddBackgroundWorkers()
            .AddBearerAuthentication()
            .AddEntryAuthorization()
            .AddServiceHealthChecks()
            .AddQueryRateLimiting()
            .AddServiceTelemetry(configuration);
    }
}
