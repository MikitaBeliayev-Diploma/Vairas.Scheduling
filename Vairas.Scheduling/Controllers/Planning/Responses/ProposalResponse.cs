namespace Vairas.Scheduling.Controllers.Planning.Responses;

/// <summary>Generated unconfirmed placements, or an infeasibility explained without disclosing anything.</summary>
/// <remarks>
/// <paramref name="UnmetPreferences"/> lists the soft preference rule codes the placements do not satisfy, separately
/// from hard-rule <paramref name="Issues"/>; it is empty when every preference holds and absent on proposals saved
/// before preference reporting existed.
/// </remarks>
public sealed record ProposalResponse(
    Guid RequestId,
    int Revision,
    RequestStatus Status,
    IReadOnlyList<CreateLessonRequest> Lessons,
    IReadOnlyList<CreateLessonRequest> TheoryLessons,
    IReadOnlyList<string> Issues,
    IReadOnlyList<string>? UnmetPreferences = null
);
