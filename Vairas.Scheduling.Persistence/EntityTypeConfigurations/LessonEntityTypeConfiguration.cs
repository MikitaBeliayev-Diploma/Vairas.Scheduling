namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class LessonEntityTypeConfiguration : IEntityTypeConfiguration<Lesson>
{
    public void Configure(EntityTypeBuilder<Lesson> builder)
    {
        builder.ToTable("lesson", tb =>
        {
            tb.HasCheckConstraint("lesson_revision_positive", @"revision > 0");
            tb.HasCheckConstraint(
                "lesson_membership_basis",
                @"(kind = 'Practical' AND group_membership_revision IS NULL) OR (kind = 'Theory' AND group_membership_revision IS NOT NULL AND group_membership_revision > 0)"
            );
            tb.HasCheckConstraint("lesson_interval", @"ends_at > starts_at");
            tb.HasCheckConstraint(
                "lesson_type",
                @"(kind = 'Practical' AND enrollment_id IS NOT NULL AND student_id IS NOT NULL AND vehicle_id IS NOT NULL AND group_id IS NULL) OR (kind = 'Theory' AND group_id IS NOT NULL AND enrollment_id IS NULL AND student_id IS NULL AND vehicle_id IS NULL)"
            );
            tb.HasCheckConstraint("lesson_reason", @"reason IS NULL OR (reason = btrim(reason) AND reason <> '')");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.SchoolId).IsRequired();
        builder.Property(x => x.Kind).HasColumnType("lesson_kind").IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.TeacherId).IsRequired();
        builder.Property(x => x.StartsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.EndsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder
            .Property(x => x.Status)
            .HasColumnType("lesson_status")
            .IsRequired()
            .HasDefaultValue(LessonStatus.Scheduled);
        builder.Property(x => x.Revision).IsRequired().HasDefaultValue(1).IsConcurrencyToken();
        builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.CategoryCode).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder.HasAlternateKey(x => new { x.Id, x.SchoolId });
        builder.HasIndex(x => new { x.SchoolId, x.StartsAt });
        builder.HasIndex(x => new
        {
            x.TeacherId,
            x.StartsAt,
            x.EndsAt,
        });
        builder.HasIndex(x => x.SourceCandidateId).IsUnique();
        builder
            .HasOne<CandidateLesson>()
            .WithMany()
            .HasForeignKey(x => x.SourceCandidateId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<RecurringLessonSeries>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.SeriesId,
                x.SchoolId,
                x.Kind,
            })
            .HasPrincipalKey(p => new
            {
                p.Id,
                p.SchoolId,
                p.Kind,
            })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
