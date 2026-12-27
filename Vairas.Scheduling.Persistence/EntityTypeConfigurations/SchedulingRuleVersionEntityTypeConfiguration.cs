namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class SchedulingRuleVersionEntityTypeConfiguration : IEntityTypeConfiguration<SchedulingRuleVersion>
{
    public void Configure(EntityTypeBuilder<SchedulingRuleVersion> builder)
    {
        builder.ToTable("scheduling_rule_version", tb =>
        {
            tb.HasCheckConstraint("rule_revision", @"revision > 0");
            tb.HasCheckConstraint("rule_source_kind", @"source_kind IN ('Legal','School')");
            tb.HasCheckConstraint(
                "rule_school_scope",
                @"(source_kind = 'Legal' AND school_id IS NULL) OR (source_kind = 'School' AND school_id IS NOT NULL)"
            );
            tb.HasCheckConstraint(
                "rule_severity",
                @"severity IN ('Hard','Preference') AND (source_kind <> 'Legal' OR severity = 'Hard')"
            );
            tb.HasCheckConstraint("rule_verification", @"verification_status IN ('Verified','Pending','Rejected')");
            tb.HasCheckConstraint(
                "rule_decision_actor",
                @"(verification_status = 'Pending' AND decided_at IS NULL AND decided_by_user_id IS NULL) OR (verification_status IN ('Verified','Rejected') AND decided_at IS NOT NULL AND decided_by_user_id IS NOT NULL)"
            );
            tb.HasCheckConstraint("rule_effective_interval", @"effective_to IS NULL OR effective_to > effective_from");
            tb.HasCheckConstraint(
                "rule_override_policy",
                @"override_policy IN ('Locked','SchoolEditable') AND ((source_kind = 'Legal' AND override_policy = 'Locked') OR (source_kind = 'School' AND override_policy = 'SchoolEditable'))"
            );
            tb.HasCheckConstraint(
                "rule_scope",
                @"scope_kind IN ('School','Instructor','Vehicle','Branch','Group','Student') AND ((scope_kind = 'School' AND scope_resource_id IS NULL) OR (scope_kind <> 'School' AND scope_resource_id IS NOT NULL))"
            );
            tb.HasCheckConstraint(
                "rule_typed_limit",
                @"(numeric_limit IS NULL AND unit IS NULL) OR (numeric_limit > 0 AND unit IS NOT NULL)"
            );
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.RuleId).IsRequired();
        builder.Property(x => x.Revision).IsRequired();
        builder.Property(x => x.SourceKind).HasMaxLength(16).IsRequired();
        builder.Property(x => x.CategoryCode).HasMaxLength(16);
        builder.Property(x => x.RuleCode).HasMaxLength(80).IsRequired();
        builder.Property(x => x.Severity).HasMaxLength(16).IsRequired();
        builder.Property(x => x.OverridePolicy).HasMaxLength(24).IsRequired();
        builder.Property(x => x.ScopeKind).HasMaxLength(24).IsRequired();
        builder.Property(x => x.DecisionReason).HasMaxLength(500);
        builder.Property(x => x.NumericLimit).HasColumnType("numeric(12,3)");
        builder.Property(x => x.Unit).HasMaxLength(32);
        builder.Property(x => x.EffectiveFrom).HasColumnType("timestamp with time zone").IsRequired();
        builder.Property(x => x.EffectiveTo).HasColumnType("timestamp with time zone");
        builder.Property(x => x.SourceReference).HasMaxLength(400).IsRequired();
        builder.Property(x => x.VerificationStatus).HasMaxLength(24).IsRequired();
        builder.Property(x => x.DecidedAt).HasColumnType("timestamp with time zone");
        builder.Property(x => x.CreatedByUserId).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone").IsRequired();
        builder.HasIndex(x => new { x.RuleId, x.Revision }).IsUnique();
        builder.HasIndex(x => new
        {
            x.SourceKind,
            x.SchoolId,
            x.RuleCode,
        });
    }
}
