namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingRequestEntityTypeConfiguration : IEntityTypeConfiguration<SchedulingRequest>
{
    public void Configure(EntityTypeBuilder<SchedulingRequest> builder)
    {
        builder.ToTable("scheduling_request", tb =>
        {
            tb.HasCheckConstraint("request_revision_positive", @"revision > 0");
            tb.HasCheckConstraint(
                "request_period",
                @"planning_start IS NULL OR planning_end IS NULL OR planning_end >= planning_start"
            );
            tb.HasCheckConstraint("request_submitted_pair", @"(submitted_at IS NULL) = (submitted_by_user_id IS NULL)");
            tb.HasCheckConstraint(
                "request_confirmed_metadata",
                @"(status = 'Confirmed' AND confirmed_at IS NOT NULL AND confirmed_operation_id IS NOT NULL) OR (status <> 'Confirmed' AND confirmed_at IS NULL AND confirmed_operation_id IS NULL)"
            );
            tb.HasCheckConstraint(
                "request_validated_metadata",
                @"status NOT IN ('Submitted','Ready','Infeasible','Stale','Superseded','Confirmed') OR (submitted_at IS NOT NULL AND planning_start IS NOT NULL AND planning_end IS NOT NULL)"
            );
            tb.HasCheckConstraint(
                "request_ready_metadata",
                @"status NOT IN ('Ready','Confirmed') OR generated_at IS NOT NULL"
            );
        });
        builder.HasKey(x => new { x.Id, x.Revision });
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.Revision).IsRequired();
        builder.Property(x => x.SchoolId).IsRequired();
        builder
            .Property(x => x.Status)
            .HasColumnType("request_status")
            .IsRequired()
            .HasDefaultValue(RequestStatus.Draft);
        builder.Property(x => x.PlanningStart).HasColumnType("date");
        builder.Property(x => x.PlanningEnd).HasColumnType("date");
        builder.Property(x => x.SubmittedAt).HasColumnType("timestamp with time zone");
        builder.Property(x => x.GeneratedAt).HasColumnType("timestamp with time zone");
        builder.Property(x => x.ConfirmedAt).HasColumnType("timestamp with time zone");
        builder.Property(x => x.CreatedByUserId).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.HasAlternateKey(x => new
        {
            x.Id,
            x.Revision,
            x.SchoolId,
        });
        builder.HasIndex(x => new { x.SchoolId, x.Status });
        builder
            .HasOne<SchedulingOperation>()
            .WithMany()
            .HasForeignKey(x => new { x.ConfirmedOperationId, x.SchoolId })
            .HasPrincipalKey(p => new { p.Id, p.SchoolId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.Property(x => x.Status).IsConcurrencyToken();
    }
}
