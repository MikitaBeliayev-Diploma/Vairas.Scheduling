namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class CandidateLessonParticipantEntityTypeConfiguration
    : IEntityTypeConfiguration<CandidateLessonParticipant>
{
    public void Configure(EntityTypeBuilder<CandidateLessonParticipant> builder)
    {
        builder.ToTable("candidate_lesson_participant", tb =>
        {
            tb.HasCheckConstraint("candidate_lesson_participant_membership_revision", @"membership_revision > 0");
        });
        builder.HasKey(x => new { x.CandidateLessonId, x.EnrollmentId });
        builder.Property(x => x.CandidateLessonId).IsRequired();
        builder.Property(x => x.EnrollmentId).IsRequired();
        builder.Property(x => x.StudentId).IsRequired();
        builder.Property(x => x.MembershipRevision).IsRequired();
        builder.HasIndex(x => new { x.CandidateLessonId, x.StudentId }).IsUnique();
        builder
            .HasOne<CandidateLesson>()
            .WithMany()
            .HasForeignKey(x => x.CandidateLessonId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
