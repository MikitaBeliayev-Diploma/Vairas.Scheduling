namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class LessonParticipantEntityTypeConfiguration : IEntityTypeConfiguration<LessonParticipant>
{
    public void Configure(EntityTypeBuilder<LessonParticipant> builder)
    {
        builder.ToTable("lesson_participant", tb =>
        {
            tb.HasCheckConstraint("lesson_participant_membership_revision", @"membership_revision > 0");
        });
        builder.HasKey(x => new { x.LessonId, x.EnrollmentId });
        builder.Property(x => x.LessonId).IsRequired();
        builder.Property(x => x.EnrollmentId).IsRequired();
        builder.Property(x => x.StudentId).IsRequired();
        builder.Property(x => x.MembershipRevision).IsRequired();
        builder.HasIndex(x => new { x.LessonId, x.StudentId }).IsUnique();
        builder.HasOne<Lesson>().WithMany().HasForeignKey(x => x.LessonId).OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.IsActive).HasDefaultValue(true);
    }
}
