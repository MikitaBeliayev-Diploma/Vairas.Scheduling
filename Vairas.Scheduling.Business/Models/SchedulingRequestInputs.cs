using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Models;

/// <summary>Incomplete editable draft; a validated submission freezes it.</summary>
public sealed record SchedulingRequestInputs(
    Guid SchoolId,
    Guid? ProgramVersionId = null,
    Guid[]? EnrollmentIds = null,
    Guid[]? GroupIds = null,
    Guid[]? TeacherIds = null,
    Guid[]? VehicleIds = null,
    DateOnly? PlanningStart = null,
    DateOnly? PlanningEnd = null,
    Guid[]? RuleVersionIds = null,
    TimeInterval[]? Windows = null,
    int? ExpectedRevision = null,
    LessonRecurrence[]? Recurrences = null
)
{
    /// <summary>
    /// Problems the owners named when this draft was saved (AC-007, AC-009): set by the service, never taken from the caller.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(
        Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    )]
    public string[]? Issues { get; init; }
}
