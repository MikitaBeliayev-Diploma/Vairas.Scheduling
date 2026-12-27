namespace Vairas.Scheduling.Configuration;

/// <summary>Binds and validates every strongly typed options section; invalid required settings fail at startup.</summary>
public static class OptionsConfiguration
{
    public static IServiceCollection AddSchedulingOptions(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        AddValidated<DatabaseOptions, DatabaseOptionsValidator>(
            services,
            configuration.GetSection(ConfigurationConstants.ConnectionStringsSection)
        );
        AddValidated<JwtOptions, JwtOptionsValidator>(
            services,
            configuration.GetSection(ConfigurationConstants.AuthenticationSection)
        );
        AddValidated<DependencyOptions, DependencyOptionsValidator>(
            services,
            configuration.GetSection(ConfigurationConstants.DependenciesSection)
        );
        AddValidated<SchedulingOptions, SchedulingOptionsValidator>(
            services,
            configuration.GetSection(ConfigurationConstants.SchedulingSection)
        );
        AddValidated<OutboxOptions, OutboxOptionsValidator>(
            services,
            configuration.GetSection(ConfigurationConstants.OutboxSection)
        );
        AddValidated<InboxOptions, InboxOptionsValidator>(
            services,
            configuration.GetSection(ConfigurationConstants.InboxSection)
        );
        // The business layer takes the plain settings object so it does not depend on the options infrastructure.
        services.AddSingleton(provider => provider.GetRequiredService<IOptions<SchedulingOptions>>().Value);
        return services;
    }

    private static void AddValidated<TOptions, TValidator>(IServiceCollection services, IConfigurationSection section)
        where TOptions : class
        where TValidator : class, IValidateOptions<TOptions>
    {
        services.AddOptions<TOptions>().Bind(section).ValidateOnStart();
        services.AddSingleton<IValidateOptions<TOptions>, TValidator>();
    }
}
