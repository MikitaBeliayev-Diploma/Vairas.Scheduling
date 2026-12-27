namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingRequestGroupEntityTypeConfiguration : IEntityTypeConfiguration<SchedulingRequestGroup>
{
    public void Configure(EntityTypeBuilder<SchedulingRequestGroup> builder)
    {
        builder.ToTable("scheduling_request_group", tb =>
        {
            tb.HasCheckConstraint("scheduling_request_group_revision", @"request_revision > 0");
        });
        builder.HasKey(x => new
        {
            x.RequestId,
            x.RequestRevision,
            x.GroupId,
        });
        builder.Property(x => x.RequestId).IsRequired();
        builder.Property(x => x.RequestRevision).IsRequired();
        builder.Property(x => x.CategoryCode).HasMaxLength(16);
        builder.Property(x => x.GroupId).IsRequired();
        builder
            .HasOne<SchedulingRequest>()
            .WithMany()
            .HasForeignKey(x => new { x.RequestId, x.RequestRevision })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
