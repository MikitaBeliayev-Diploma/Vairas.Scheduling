using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Models;

/// <summary>Immutable required teaching demand and finite admissible placement options from owners.</summary>
public sealed record PlanningDemand(
    Guid DemandId,
    LessonKind Kind,
    int DurationMinutes,
    int Count,
    CreateLessonCommand[] Options
);
