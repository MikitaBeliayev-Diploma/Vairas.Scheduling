using Vairas.Scheduling.Domain;

namespace Vairas.Scheduling.Business;

/// <summary>
/// One earlier state of a lesson, kept when it was moved, cancelled, completed or corrected (US-009, AC-021).
/// The values are those the lesson had before the change that produced the given revision.
/// </summary>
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
