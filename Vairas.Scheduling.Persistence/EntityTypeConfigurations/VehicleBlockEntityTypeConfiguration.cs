namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class VehicleBlockEntityTypeConfiguration : IEntityTypeConfiguration<VehicleBlock>
{
    public void Configure(EntityTypeBuilder<VehicleBlock> builder)
    {
        builder.ToTable("vehicle_block").HasKey(x => x.Id);
        builder.HasIndex(x => new { x.VehicleId, x.Status });
    }
}
