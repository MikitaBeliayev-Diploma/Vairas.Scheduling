namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingRequestEnrollmentEntityTypeConfiguration
    : IEntityTypeConfiguration<SchedulingRequestEnrollment>
{
    public void Configure(EntityTypeBuilder<SchedulingRequestEnrollment> builder)
    {
        builder.ToTable("scheduling_request_enrollment", tb =>
        {
            tb.HasCheckConstraint("scheduling_request_enrollment_revision", @"request_revision > 0");
        });
        builder.HasKey(x => new
        {
            x.RequestId,
            x.RequestRevision,
            x.EnrollmentId,
        });
        builder.Property(x => x.RequestId).IsRequired();
        builder.Property(x => x.RequestRevision).IsRequired();
        builder.Property(x => x.EnrollmentId).IsRequired();
        builder.Property(x => x.CategoryCode).HasMaxLength(16);
        builder
            .HasOne<SchedulingRequest>()
            .WithMany()
            .HasForeignKey(x => new { x.RequestId, x.RequestRevision })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
