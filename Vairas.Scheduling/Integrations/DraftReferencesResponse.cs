namespace Vairas.Scheduling.Integrations;

/// <summary>What School Management answers about the enrollments, groups and teachers a draft names.</summary>
public sealed record DraftReferencesResponse(
    bool Allowed,
    Guid SchoolId,
    Guid ActorUserId,
    Guid[]? IneligibleTeacherIds = null
);
