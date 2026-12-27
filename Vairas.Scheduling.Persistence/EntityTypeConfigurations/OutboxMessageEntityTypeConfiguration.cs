namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class OutboxMessageEntityTypeConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_message").HasKey(x => x.Id);
        builder.HasIndex(x => new { x.PublishedAt, x.AvailableAt });
    }
}
