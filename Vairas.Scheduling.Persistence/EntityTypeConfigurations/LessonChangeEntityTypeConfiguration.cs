namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class LessonChangeEntityTypeConfiguration : IEntityTypeConfiguration<LessonChange>
{
    public void Configure(EntityTypeBuilder<LessonChange> builder)
    {
        builder.ToTable("lesson_change", tb =>
        {
            tb.HasCheckConstraint("history_revision_positive", @"revision > 1");
            tb.HasCheckConstraint("history_previous_interval", @"previous_end > previous_start");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.SchoolId).IsRequired();
        builder.Property(x => x.LessonId).IsRequired();
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.Revision).IsRequired();
        builder.Property(x => x.PreviousStatus).HasColumnType("lesson_status").IsRequired();
        builder.Property(x => x.PreviousStart).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.PreviousEnd).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.PreviousTeacherId).IsRequired();
        builder.Property(x => x.PreviousBranchId).IsRequired();
        builder.Property(x => x.ChangedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.HasIndex(x => new { x.LessonId, x.Revision }).IsUnique();
        builder
            .HasOne<Lesson>()
            .WithMany()
            .HasForeignKey(x => new { x.LessonId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<SchedulingOperation>()
            .WithMany()
            .HasForeignKey(x => new { x.OperationId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
