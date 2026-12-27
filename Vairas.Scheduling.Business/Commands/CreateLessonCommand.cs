using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Commands;

/// <summary>Exact physical interval, school and resources of a lesson command.</summary>
/// <param name="Reason">Optional practical-only reason for an additional lesson (US-010/AC-024): trimmed, at most 500 characters; blank means omitted. Omitted when null so earlier command fingerprints stay unchanged.</param>
public sealed record CreateLessonCommand(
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
