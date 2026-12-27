namespace Vairas.Scheduling.Controllers.Lessons.Responses;

/// <summary>One earlier state of a lesson: the values it had before the change that produced the revision.</summary>
/// <remarks>Kept when a lesson is moved, cancelled, completed or corrected (US-009, AC-021).</remarks>
public sealed record LessonChangeResponse(
    int Revision,
    DateTimeOffset ChangedAt,
    LessonStatus PreviousStatus,
    DateTimeOffset PreviousStartsAt,
    DateTimeOffset PreviousEndsAt,
    Guid PreviousTeacherId,
    Guid? PreviousVehicleId,
    Guid PreviousBranchId,
    DateTimeOffset? PreviousActualStart,
    DateTimeOffset? PreviousActualEnd
);
