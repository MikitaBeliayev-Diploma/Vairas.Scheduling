using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Commands;

/// <summary>Appointment allocation; readiness and results are owned by Learning.</summary>
public sealed record CreateAssessmentAppointmentCommand(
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
