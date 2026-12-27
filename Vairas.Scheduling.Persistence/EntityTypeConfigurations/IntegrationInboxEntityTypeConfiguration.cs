namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class IntegrationInboxEntityTypeConfiguration : IEntityTypeConfiguration<IntegrationInbox>
{
    public void Configure(EntityTypeBuilder<IntegrationInbox> builder)
    {
        builder.ToTable("integration_inbox").HasKey(x => x.EventId);
        builder.Property(x => x.Producer).HasMaxLength(32);
        builder.Property(x => x.EventType).HasMaxLength(64);
        builder.Property(x => x.Fingerprint).HasMaxLength(64);
        builder.Property(x => x.Outcome).HasMaxLength(32);
    }
}
