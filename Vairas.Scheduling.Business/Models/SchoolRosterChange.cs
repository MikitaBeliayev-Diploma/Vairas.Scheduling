namespace Vairas.Scheduling.Business.Models;

/// <summary>Future lesson's complete replacement roster under an exact School membership version.</summary>
public sealed record SchoolRosterChange(
    Guid LessonId,
    int ExpectedRevision,
    long MembershipRevision,
    Participant[] Participants
);
