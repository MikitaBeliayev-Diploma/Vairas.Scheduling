namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingOperationEntityTypeConfiguration : IEntityTypeConfiguration<SchedulingOperation>
{
    public void Configure(EntityTypeBuilder<SchedulingOperation> builder)
    {
        builder.ToTable("scheduling_operation", tb =>
        {
            tb.HasCheckConstraint(
                "operation_action",
                @"action_type IN ('ConfirmSchedule','CreateLesson','Reschedule','Cancel','ChangeGroup','CompleteLesson','CreateAssessment','CancelAssessment')"
            );
            tb.HasCheckConstraint("operation_channel", @"channel IN ('Web','MCP','Internal')");
            tb.HasCheckConstraint("operation_request_pair", @"(request_id IS NULL) = (request_revision IS NULL)");
            tb.HasCheckConstraint(
                "operation_finished",
                @"(status = 'Pending' AND finished_at IS NULL) OR (status = 'ReconciliationPending') OR (status IN ('Committed','Rejected') AND finished_at IS NOT NULL)"
            );
            tb.HasCheckConstraint(
                "operation_expected_revision",
                @"expected_lesson_revision IS NULL OR expected_lesson_revision > 0"
            );
            tb.HasCheckConstraint("operation_target_xor", @"target_lesson_id IS NULL OR target_appointment_id IS NULL");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.SchoolId).IsRequired();
        builder.Property(x => x.ActionType).HasMaxLength(32).IsRequired();
        builder.Property(x => x.ActorUserId).IsRequired();
        builder.Property(x => x.Channel).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Reason).HasMaxLength(500);
        builder
            .Property(x => x.Status)
            .HasColumnType("operation_status")
            .IsRequired()
            .HasDefaultValue(OperationStatus.Pending);
        builder.Property(x => x.StartedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.FinishedAt).HasColumnType("timestamp with time zone");
        builder.Property(x => x.OutcomeCode).HasMaxLength(64);
        builder.Property(x => x.UserConfirmedAt).HasColumnType("timestamp with time zone");
        builder.HasAlternateKey(x => new { x.Id, x.SchoolId });
        builder
            .HasOne<SchedulingRequest>()
            .WithMany()
            .HasForeignKey(x => new
            {
                x.RequestId,
                x.RequestRevision,
                x.SchoolId,
            })
            .HasPrincipalKey(p => new
            {
                p.Id,
                p.Revision,
                p.SchoolId,
            })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Lesson>()
            .WithMany()
            .HasForeignKey(x => new { x.TargetLessonId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<Lesson>()
            .WithMany()
            .HasForeignKey(x => new { x.ResultLessonId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AssessmentAppointment>()
            .WithMany()
            .HasForeignKey(x => new { x.TargetAppointmentId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<AssessmentAppointment>()
            .WithMany()
            .HasForeignKey(x => new { x.ResultAppointmentId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Fingerprint).HasMaxLength(64);
    }
}
