namespace Vairas.Scheduling.Business.Models;

/// <summary>Authenticated current user and independently validated delegation.</summary>
public sealed record SchedulingActor(
    Guid IdentityId,
    Guid UserId,
    Guid? StudentId,
    Guid? TeacherId,
    string Channel,
    string? Workload,
    DateTimeOffset ValidUntil,
    Guid? ConfirmationId = null,
    LessonAction? ConfirmedAction = null
);
