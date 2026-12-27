namespace Vairas.Scheduling.Persistence;

public sealed class DesignTimeFactory : IDesignTimeDbContextFactory<SchedulingDbContext>
{
    public SchedulingDbContext CreateDbContext(string[] args)
    {
        return new(
            new DbContextOptionsBuilder<SchedulingDbContext>()
                .UseNpgsql(
                    Environment.GetEnvironmentVariable("VAIRAS_MIGRATION_CONNECTION")
                        ?? "Host=localhost;Database=vairas_scheduling;Username=v_scheduling_migration"
                )
                .Options
        );
    }
}
