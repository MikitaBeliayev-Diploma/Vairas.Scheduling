namespace Vairas.Scheduling.Controllers.Planning.Requests;

/// <summary>Optimistic source revision for an action.</summary>
public sealed record RevisionRequest(int ExpectedRevision);
