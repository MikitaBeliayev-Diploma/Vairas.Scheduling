namespace Vairas.Scheduling.Controllers.Planning.Responses;

/// <summary>Published immutable school rule version.</summary>
public sealed record RuleResponse(Guid RuleVersionId, Guid RuleId, int Revision, string Status);
