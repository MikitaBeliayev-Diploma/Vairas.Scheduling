namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchoolTransitionEntityTypeConfiguration : IEntityTypeConfiguration<SchoolTransition>
{
    public void Configure(EntityTypeBuilder<SchoolTransition> builder)
    {
        builder.ToTable("school_transition").HasKey(x => x.Id);
        builder.HasIndex(x => new { x.SchoolId, x.Status });
    }
}
