namespace Vairas.Scheduling.Domain.Entities;

public sealed class GateCommand
{
    public required Guid Id { get; set; }
    public required Guid SchoolId { get; set; }
    public string Fingerprint { get; set; } = "";
    public string Kind { get; set; } = "";
    public string ResultJson { get; set; } = "";
    public int HttpStatus { get; set; }
}
