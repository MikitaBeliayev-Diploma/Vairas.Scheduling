namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>What Scheduling asks the Chat service, where a person confirms an action the assistant prepared.</summary>
public interface IChatBackendClient
{
    /// <summary>Whether the person confirmed exactly this lesson action and the confirmation is still valid.</summary>
    Task<LessonAuthorization> AuthorizeActionAsync(LessonAuthorizationQuery query, CancellationToken ct);

    /// <summary>When the person confirmed the operation; fails when there is no valid confirmation of it.</summary>
    Task<DateTimeOffset> ConfirmAsync(SchedulingActor actor, Guid operation, string fingerprint, CancellationToken ct);
}
