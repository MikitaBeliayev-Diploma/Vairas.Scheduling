namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingRequestResourceEntityTypeConfiguration
    : IEntityTypeConfiguration<SchedulingRequestResource>
{
    public void Configure(EntityTypeBuilder<SchedulingRequestResource> builder)
    {
        builder.ToTable("scheduling_request_resource", tb =>
        {
            tb.HasCheckConstraint("scheduling_request_resource_revision", @"request_revision > 0");
            tb.HasCheckConstraint("resource_kind_valid", @"resource_kind IN ('Instructor','Vehicle','Branch')");
            tb.HasCheckConstraint(
                "resource_source_revision",
                @"eligibility_revision IS NULL OR eligibility_revision > 0"
            );
        });
        builder.HasKey(x => new
        {
            x.RequestId,
            x.RequestRevision,
            x.ResourceKind,
            x.ResourceId,
        });
        builder.Property(x => x.RequestId).IsRequired();
        builder.Property(x => x.RequestRevision).IsRequired();
        builder.Property(x => x.ResourceKind).HasMaxLength(24).IsRequired();
        builder.Property(x => x.ResourceId).IsRequired();
        builder
            .HasOne<SchedulingRequest>()
            .WithMany()
            .HasForeignKey(x => new { x.RequestId, x.RequestRevision })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
