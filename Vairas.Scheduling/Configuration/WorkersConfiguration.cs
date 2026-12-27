namespace Vairas.Scheduling.Configuration;

public static class WorkersConfiguration
{
    /// <summary>The worker that publishes the events of the service and the one that consumes the events of users.</summary>
    public static IServiceCollection AddBackgroundWorkers(this IServiceCollection services)
    {
        services.AddSingleton<ServiceBusClients>();
        services.AddSingleton<IEventSender, SchedulingEventSender>();
        services.AddHostedService<OutboxWorker>();
        services.AddHostedService<InboxWorker>();
        return services;
    }
}
