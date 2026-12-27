// EF Core / Npgsql 9+ persistence model generated from Database/Vairas_Scheduling_FINAL.dbml.
// Types in other bounded contexts remain logical IDs only.
namespace Vairas.Scheduling.Domain.Entities;

public sealed class SchedulingRequest
{
    public required Guid Id { get; set; }
    public int Revision { get; set; }
    public required Guid SchoolId { get; set; }
    public RequestStatus Status { get; set; }
    public DateOnly? PlanningStart { get; set; }
    public DateOnly? PlanningEnd { get; set; }
    public Guid? SubmittedByUserId { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public DateTimeOffset? GeneratedAt { get; set; }
    public Guid? ConfirmedOperationId { get; set; }
    public DateTimeOffset? ConfirmedAt { get; set; }
    public required Guid CreatedByUserId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public string InputsJson { get; set; } = "";
    public string BasisJson { get; set; } = "";
    public long SchoolRevision { get; set; }
}
