// EF Core / Npgsql 9+ persistence model generated from Database/Vairas_Scheduling_FINAL.dbml.
// Types in other bounded contexts remain logical IDs only.
namespace Vairas.Scheduling.Domain.Entities;

public sealed class AssessmentAppointment
{
    public required Guid Id { get; set; }
    public required Guid SchoolId { get; set; }
    public LessonKind Kind { get; set; }
    public required Guid EnrollmentId { get; set; }
    public required Guid StudentId { get; set; }
    public required Guid AssessmentDefinitionId { get; set; }
    public Guid? OutstandingRequirementId { get; set; }
    public string Reason { get; set; } = null!;
    public required Guid TeacherId { get; set; }
    public Guid? VehicleId { get; set; }
    public required Guid BranchId { get; set; }
    public string CategoryCode { get; set; } = null!;
    public DateTimeOffset StartsAt { get; set; }
    public DateTimeOffset EndsAt { get; set; }
    public LessonStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public required Guid ReadinessEvaluationId { get; set; }
    public int Revision { get; set; } = 1;
}
