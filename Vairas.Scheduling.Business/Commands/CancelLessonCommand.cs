namespace Vairas.Scheduling.Business.Commands;

/// <summary>Cancel a resource allocation.</summary>
public sealed record CancelLessonCommand(int ExpectedVersion, string Reason);
