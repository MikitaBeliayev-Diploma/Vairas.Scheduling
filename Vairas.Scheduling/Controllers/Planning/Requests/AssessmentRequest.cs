namespace Vairas.Scheduling.Controllers.Planning.Requests;

/// <summary>Appointment allocation; readiness and results are owned by Learning.</summary>
public sealed record AssessmentRequest(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid AssessmentDefinitionVersionId,
    Guid ReadinessEvaluationId,
    Guid TeacherId,
    Guid BranchId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Reason,
    Guid? VehicleId = null
);
