namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchoolBarrierEntityTypeConfiguration : IEntityTypeConfiguration<SchoolBarrier>
{
    public void Configure(EntityTypeBuilder<SchoolBarrier> builder)
    {
        builder.ToTable("school_barrier").HasKey(x => x.SchoolId);
    }
}
