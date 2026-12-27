namespace Vairas.Scheduling.Controllers.Common.Requests;

/// <summary>Move the slot without changing participant identity.</summary>
public sealed record RescheduleLessonRequest(
    int ExpectedVersion,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Reason
);
