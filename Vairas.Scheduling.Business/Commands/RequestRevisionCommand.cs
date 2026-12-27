namespace Vairas.Scheduling.Business.Commands;

/// <summary>Optimistic source revision for an action.</summary>
public sealed record RequestRevisionCommand(int ExpectedRevision);
