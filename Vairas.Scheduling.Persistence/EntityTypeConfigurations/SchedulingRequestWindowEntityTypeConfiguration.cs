namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingRequestWindowEntityTypeConfiguration : IEntityTypeConfiguration<SchedulingRequestWindow>
{
    public void Configure(EntityTypeBuilder<SchedulingRequestWindow> builder)
    {
        builder.ToTable("scheduling_request_window", tb =>
        {
            tb.HasCheckConstraint("window_interval", @"ends_at > starts_at");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.RequestId).IsRequired();
        builder.Property(x => x.RequestRevision).IsRequired();
        builder.Property(x => x.StartsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.EndsAt).HasColumnType("timestamp with time zone").IsRequired();
        builder
            .HasOne<SchedulingRequest>()
            .WithMany()
            .HasForeignKey(x => new { x.RequestId, x.RequestRevision })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
