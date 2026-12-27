namespace Vairas.Scheduling.Integrations;

/// <summary>What the Authentication service answers about a session.</summary>
public sealed record SessionValidationResponse(bool Active, Guid IdentityId, Guid SessionId, DateTimeOffset ValidUntil);
