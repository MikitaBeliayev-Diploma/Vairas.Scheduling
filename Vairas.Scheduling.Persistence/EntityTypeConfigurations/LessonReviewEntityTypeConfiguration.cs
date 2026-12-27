namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class LessonReviewEntityTypeConfiguration : IEntityTypeConfiguration<LessonReview>
{
    public void Configure(EntityTypeBuilder<LessonReview> builder)
    {
        builder.ToTable("lesson_review").HasKey(x => x.Id);
        builder
            .HasIndex(x => new
            {
                x.SourceEventId,
                x.TargetKind,
                x.TargetId,
            })
            .IsUnique();
        builder.HasIndex(x => new { x.SchoolId, x.ResolvedAt });
        builder.Property(x => x.TargetKind).HasMaxLength(32);
        builder.Property(x => x.ReasonCode).HasMaxLength(64);
        builder.Property(x => x.SubjectRole).HasMaxLength(16);
        builder.Property(x => x.ResolutionNote).HasMaxLength(500);
    }
}
