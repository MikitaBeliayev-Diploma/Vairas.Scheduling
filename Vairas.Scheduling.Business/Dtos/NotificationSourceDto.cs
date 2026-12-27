namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Minimal current owner fact and exact committed participant identities; no email or personal details.</summary>
public sealed record NotificationSourceDto(
    Guid SchoolId,
    Guid SourceId,
    long Revision,
    string Kind,
    string Status,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    Guid[] EnrollmentIds,
    Guid? TeacherId,
    DateTimeOffset? AssessedAt,
    string? Outcome
);
