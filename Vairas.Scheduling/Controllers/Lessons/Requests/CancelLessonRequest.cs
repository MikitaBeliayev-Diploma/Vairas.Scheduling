namespace Vairas.Scheduling.Controllers.Lessons.Requests;

/// <summary>Cancel a resource allocation.</summary>
public sealed record CancelLessonRequest(int ExpectedVersion, string Reason);
