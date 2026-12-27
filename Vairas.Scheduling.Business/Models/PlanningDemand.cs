namespace Vairas.Scheduling.Business.Models;

/// <summary>Immutable required teaching demand and finite admissible placement options from owners.</summary>
public sealed record PlanningDemand(
    Guid DemandId,
    LessonKind Kind,
    int DurationMinutes,
    int Count,
    CreateLessonCommand[] Options
);
