using Vairas.Scheduling.Business;
using Vairas.Scheduling.Integrations;
using Vairas.Scheduling.Persistence;

namespace Vairas.Scheduling.Configuration;

/// <summary>Application services; infrastructure registrations live in the dedicated Configure* classes.</summary>
public static class ConfigureDependencyInjection
{
    public static IServiceCollection AddSchedulingServices(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddBusiness();
        services.AddScoped<IOwners, Owners>();
        services.AddScoped<ISchoolTransitionAuthority, Owners>();
        services.AddScoped<IVehicleGateAuthority, Owners>();
        services.AddScoped<ISchedulingActorFactory, SchedulingActorFactory>();
        return services;
    }
}
