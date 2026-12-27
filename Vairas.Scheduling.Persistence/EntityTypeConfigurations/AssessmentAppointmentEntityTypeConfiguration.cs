namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class AssessmentAppointmentEntityTypeConfiguration : IEntityTypeConfiguration<AssessmentAppointment>
{
    public void Configure(EntityTypeBuilder<AssessmentAppointment> builder)
    {
        builder.ToTable("assessment_appointment", tb =>
        {
            tb.HasCheckConstraint("assessment_interval", @"ends_at > starts_at");
            tb.HasCheckConstraint(
                "assessment_type",
                @"(kind = 'Practical' AND vehicle_id IS NOT NULL) OR (kind = 'Theory' AND vehicle_id IS NULL)"
            );
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.SchoolId).IsRequired();
        builder.Property(x => x.Kind).HasColumnType("lesson_kind").IsRequired();
        builder.Property(x => x.EnrollmentId).IsRequired();
        builder.Property(x => x.StudentId).IsRequired();
        builder.Property(x => x.AssessmentDefinitionId).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.TeacherId).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.CategoryCode).HasMaxLength(16).IsRequired();
        builder.Property(x => x.StartsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.EndsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder
            .Property(x => x.Status)
            .HasColumnType("lesson_status")
            .IsRequired()
            .HasDefaultValue(LessonStatus.Scheduled);
        builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.HasAlternateKey(x => new { x.Id, x.SchoolId });
        builder.Property(x => x.Revision).IsConcurrencyToken();
    }
}
