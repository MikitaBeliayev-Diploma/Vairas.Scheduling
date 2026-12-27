namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class CandidateLessonEntityTypeConfiguration : IEntityTypeConfiguration<CandidateLesson>
{
    public void Configure(EntityTypeBuilder<CandidateLesson> builder)
    {
        builder.ToTable("candidate_lesson", tb =>
        {
            tb.HasCheckConstraint("candidate_interval", @"ends_at > starts_at");
            tb.HasCheckConstraint(
                "candidate_type",
                @"(kind = 'Practical' AND enrollment_id IS NOT NULL AND student_id IS NOT NULL AND vehicle_id IS NOT NULL AND group_id IS NULL) OR (kind = 'Theory' AND group_id IS NOT NULL AND enrollment_id IS NULL AND student_id IS NULL AND vehicle_id IS NULL)"
            );
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.RequestId).IsRequired();
        builder.Property(x => x.RequestRevision).IsRequired();
        builder.Property(x => x.Kind).HasColumnType("lesson_kind").IsRequired();
        builder.Property(x => x.TeacherId).IsRequired();
        builder.Property(x => x.BranchId).IsRequired();
        builder.Property(x => x.StartsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.EndsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.CategoryCode).HasMaxLength(16).IsRequired();
        builder.HasIndex(x => new { x.RequestId, x.RequestRevision });
        builder.HasAlternateKey(x => new
        {
            x.Id,
            x.RequestId,
            x.RequestRevision,
        });
        builder
            .HasOne<SchedulingRequest>()
            .WithMany()
            .HasForeignKey(x => new { x.RequestId, x.RequestRevision })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<RecurringLessonSeries>()
            .WithMany()
            .HasForeignKey(x => x.SeriesId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
