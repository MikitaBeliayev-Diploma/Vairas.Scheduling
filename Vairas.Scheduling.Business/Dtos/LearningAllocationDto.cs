namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Scheduled physical allocation duration, never credited teaching minutes.</summary>
public sealed record LearningAllocationDto(
    Guid LessonId,
    LessonKind Kind,
    Guid? EnrollmentId,
    Guid? GroupId,
    int Minutes,
    string Status
);
