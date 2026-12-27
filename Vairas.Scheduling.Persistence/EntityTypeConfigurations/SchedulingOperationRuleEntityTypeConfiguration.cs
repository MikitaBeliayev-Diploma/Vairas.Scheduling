namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingOperationRuleEntityTypeConfiguration : IEntityTypeConfiguration<SchedulingOperationRule>
{
    public void Configure(EntityTypeBuilder<SchedulingOperationRule> builder)
    {
        builder.ToTable("scheduling_operation_rule");
        builder.HasKey(x => new { x.OperationId, x.RuleVersionId });
        builder.Property(x => x.OperationId).IsRequired();
        builder.Property(x => x.RuleVersionId).IsRequired();
        builder
            .HasOne<SchedulingOperation>()
            .WithMany()
            .HasForeignKey(x => x.OperationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder
            .HasOne<SchedulingRuleVersion>()
            .WithMany()
            .HasForeignKey(x => x.RuleVersionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
