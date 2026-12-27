namespace Vairas.Scheduling.Configuration;

public static class HealthChecksConfiguration
{
    private const string DatabaseCheckName = "database";
    private const string ReadyTag = "ready";

    public static IServiceCollection AddServiceHealthChecks(this IServiceCollection services)
    {
        services
            .AddHealthChecks()
            .AddDbContextCheck<SchedulingDbContext>(
                DatabaseCheckName,
                tags: [ReadyTag],
                customTestQuery: CanReadEveryTableAsync
            );
        return services;
    }

    /// <summary>
    /// Ready means the migrations are applied and the service may read its tables, not only that a connection
    /// opens. The results are not used: a missing table or a lost grant makes a query throw. No school is selected
    /// here, so row-level security shows these queries no rows.
    /// </summary>
    private static async Task<bool> CanReadEveryTableAsync(SchedulingDbContext db, CancellationToken ct)
    {
        await db.Lessons.AnyAsync(ct);
        await db.LessonParticipants.AnyAsync(ct);
        await db.ReservationClaims.AnyAsync(ct);
        await db.SchedulingOperations.AnyAsync(ct);
        await db.SchoolBarriers.AnyAsync(ct);
        await db.LessonReviews.AnyAsync(ct);
        await db.OutboxMessages.AnyAsync(ct);
        return true;
    }

    public static WebApplication MapServiceHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks($"{ApiConstants.HealthPathPrefix}/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks(
            $"{ApiConstants.HealthPathPrefix}/ready",
            new HealthCheckOptions { Predicate = check => check.Tags.Contains(ReadyTag) }
        );
        return app;
    }
}
