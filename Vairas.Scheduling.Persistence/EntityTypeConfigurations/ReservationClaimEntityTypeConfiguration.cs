namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class ReservationClaimEntityTypeConfiguration : IEntityTypeConfiguration<ReservationClaim>
{
    public void Configure(EntityTypeBuilder<ReservationClaim> builder)
    {
        builder.ToTable("reservation_claim", tb =>
        {
            tb.HasCheckConstraint("claim_interval", @"ends_at > starts_at");
            tb.HasCheckConstraint(
                "claim_owner",
                @"(lesson_id IS NOT NULL)::int + (assessment_appointment_id IS NOT NULL)::int = 1"
            );
            tb.HasCheckConstraint("claim_kind", @"resource_kind IN ('Student','Instructor','Vehicle','Group')");
            tb.HasCheckConstraint(
                "claim_release",
                @"(status = 'Active' AND released_at IS NULL) OR (status = 'Released' AND released_at IS NOT NULL AND released_at >= created_at)"
            );
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.SchoolId).IsRequired();
        builder.Property(x => x.ResourceKind).HasMaxLength(24).IsRequired();
        builder.Property(x => x.ResourceKey).IsRequired();
        builder.Property(x => x.StartsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.EndsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder
            .Property(x => x.Status)
            .HasColumnType("reservation_status")
            .IsRequired()
            .HasDefaultValue(ReservationStatus.Active);
        builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.ReleasedAt).HasColumnType("timestamp with time zone");
        builder.HasIndex(x => new
        {
            x.ResourceKind,
            x.ResourceKey,
            x.StartsAt,
            x.EndsAt,
        });
        builder.HasIndex(x => new
        {
            x.LessonId,
            x.ResourceKind,
            x.ResourceKey,
        });
        builder
            .HasOne<SchedulingOperation>()
            .WithMany()
            .HasForeignKey(x => new { x.OperationId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Lesson>()
            .WithMany()
            .HasForeignKey(x => new { x.LessonId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AssessmentAppointment>()
            .WithMany()
            .HasForeignKey(x => new { x.AssessmentAppointmentId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
