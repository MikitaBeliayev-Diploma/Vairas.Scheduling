namespace Vairas.Scheduling.Security.Authorization;

public sealed record SchedulingEntryRequirement(string? Scope = null) : IAuthorizationRequirement;
