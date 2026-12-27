namespace Vairas.Scheduling.Persistence.EntityTypeConfigurations;

public sealed class GateCommandEntityTypeConfiguration : IEntityTypeConfiguration<GateCommand>
{
    public void Configure(EntityTypeBuilder<GateCommand> builder)
    {
        builder.ToTable("gate_command").HasKey(x => x.Id);
    }
}
