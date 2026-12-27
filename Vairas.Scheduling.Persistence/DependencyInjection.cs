namespace Vairas.Scheduling.Persistence;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the database context, the repositories and the unit of work. The connection string is asked for
    /// when it is first needed, so a host built for a test can still replace the configuration.
    /// </summary>
    public static IServiceCollection AddPersistence(
        this IServiceCollection services,
        Func<IServiceProvider, string> connectionString
    )
    {
        services.AddDbContext<SchedulingDbContext>(
            (provider, options) => SchedulingDatabase.Configure(options, connectionString(provider))
        );
        services.AddScoped<ILessonRepository, LessonRepository>();
        services.AddScoped<IAssessmentAppointmentRepository, AssessmentAppointmentRepository>();
        services.AddScoped<IReservationClaimRepository, ReservationClaimRepository>();
        services.AddScoped<ISchedulingOperationRepository, SchedulingOperationRepository>();
        services.AddScoped<ISchedulingRequestRepository, SchedulingRequestRepository>();
        services.AddScoped<ICandidateLessonRepository, CandidateLessonRepository>();
        services.AddScoped<ISchedulingRuleVersionRepository, SchedulingRuleVersionRepository>();
        services.AddScoped<IVehicleBlockRepository, VehicleBlockRepository>();
        services.AddScoped<IGateCommandRepository, GateCommandRepository>();
        services.AddScoped<ISchoolTransitionRepository, SchoolTransitionRepository>();
        services.AddScoped<ILessonReviewRepository, LessonReviewRepository>();
        services.AddScoped<IIntegrationInboxRepository, IntegrationInboxRepository>();
        services.AddScoped<IOutboxMessageRepository, OutboxMessageRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        return services;
    }
}
