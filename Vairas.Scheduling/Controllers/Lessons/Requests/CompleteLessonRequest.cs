namespace Vairas.Scheduling.Controllers.Lessons.Requests;

/// <summary>Physical completion facts, distinct from credited teaching minutes.</summary>
public sealed record CompleteLessonRequest(int ExpectedVersion, DateTimeOffset ActualStart, DateTimeOffset ActualEnd);
