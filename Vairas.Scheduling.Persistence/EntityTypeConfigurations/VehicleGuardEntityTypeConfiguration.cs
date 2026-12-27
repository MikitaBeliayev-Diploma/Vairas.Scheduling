namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class VehicleGuardEntityTypeConfiguration : IEntityTypeConfiguration<VehicleGuard>
{
    public void Configure(EntityTypeBuilder<VehicleGuard> builder)
    {
        builder.ToTable("vehicle_guard").HasKey(x => x.VehicleId);
    }
}
