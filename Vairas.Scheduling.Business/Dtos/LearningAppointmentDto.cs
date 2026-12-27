namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Exact optional calendar appointment identity for Learning result validation.</summary>
public sealed record LearningAppointmentDto(
    Guid SchoolId,
    Guid EnrollmentId,
    Guid DefinitionVersionId,
    Guid TeacherId,
    string Status,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt
);
