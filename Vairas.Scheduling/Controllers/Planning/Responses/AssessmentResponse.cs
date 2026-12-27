namespace Vairas.Scheduling.Controllers.Planning.Responses;

/// <summary>Appointment identity and optimistic revision.</summary>
public sealed record AssessmentResponse(
    Guid AppointmentId,
    Guid SchoolId,
    LessonStatus Status,
    int Version,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt
);
