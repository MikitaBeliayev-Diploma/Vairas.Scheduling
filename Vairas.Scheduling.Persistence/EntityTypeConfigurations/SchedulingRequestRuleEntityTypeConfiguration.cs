namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingRequestRuleEntityTypeConfiguration : IEntityTypeConfiguration<SchedulingRequestRule>
{
    public void Configure(EntityTypeBuilder<SchedulingRequestRule> builder)
    {
        builder.ToTable("scheduling_request_rule", tb =>
        {
            tb.HasCheckConstraint("scheduling_request_rule_revision", @"request_revision > 0");
        });
        builder.HasKey(x => new
        {
            x.RequestId,
            x.RequestRevision,
            x.RuleVersionId,
        });
        builder.Property(x => x.RequestId).IsRequired();
        builder.Property(x => x.RequestRevision).IsRequired();
        builder.Property(x => x.RuleVersionId).IsRequired();
        builder
            .HasOne<SchedulingRuleVersion>()
            .WithMany()
            .HasForeignKey(x => x.RuleVersionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<SchedulingRequest>()
            .WithMany()
            .HasForeignKey(x => new { x.RequestId, x.RequestRevision })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
