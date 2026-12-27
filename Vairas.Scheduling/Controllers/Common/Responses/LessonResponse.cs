namespace Vairas.Scheduling.Controllers.Common.Responses;

/// <summary>Saved lesson view, independent of EF entities.</summary>
public sealed record LessonResponse(
    Guid LessonId,
    Guid SchoolId,
    LessonKind Kind,
    LessonStatus Status,
    int Version,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    DateTimeOffset? ActualStart,
    DateTimeOffset? ActualEnd,
    Guid TeacherId,
    Guid? EnrollmentId,
    Guid? StudentId,
    Guid? VehicleId,
    Guid? GroupId,
    long? GroupMembershipRevision,
    string? Reason = null
);
