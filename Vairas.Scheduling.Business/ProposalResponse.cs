using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vairas.Scheduling.Domain;
using Vairas.Scheduling.Domain.Rules;

namespace Vairas.Scheduling.Business;

/// <summary>
/// Generated unconfirmed placements or safely explained infeasibility. <paramref name="UnmetPreferences"/> lists the soft
/// preference rule codes the placements do not satisfy, separately from hard-rule <paramref name="Issues"/>; it is empty when every
/// preference holds and absent on proposals saved before preference reporting existed.
/// </summary>
public sealed record ProposalResponse(
    Guid RequestId,
    int Revision,
    RequestStatus Status,
    IReadOnlyList<CreateLessonRequest> Lessons,
    IReadOnlyList<CreateLessonRequest> TheoryLessons,
    IReadOnlyList<string> Issues,
    IReadOnlyList<string>? UnmetPreferences = null
);
