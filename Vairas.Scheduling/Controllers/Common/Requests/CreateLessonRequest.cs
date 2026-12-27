using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Controllers.Common.Requests;

/// <summary>Exact physical interval, school and resources of a lesson command.</summary>
public sealed record CreateLessonRequest(
    Guid SchoolId,
    Guid BranchId,
    Guid TeacherId,
    string Category,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    Guid? EnrollmentId = null,
    Guid? StudentId = null,
    Guid? VehicleId = null,
    Guid? GroupId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Reason = null
);
