using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Discoverable assessment allocation with its exact enrollment and definition identities.</summary>
public sealed record AssessmentAppointmentDetailDto(
    Guid AppointmentId,
    Guid SchoolId,
    Guid EnrollmentId,
    Guid AssessmentDefinitionVersionId,
    Guid ReadinessEvaluationId,
    Guid TeacherId,
    LessonStatus Status,
    int Version,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt
);
