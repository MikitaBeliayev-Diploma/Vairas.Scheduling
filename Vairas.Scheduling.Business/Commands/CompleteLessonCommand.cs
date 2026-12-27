namespace Vairas.Scheduling.Business.Commands;

/// <summary>Physical completion facts, distinct from credited teaching minutes.</summary>
public sealed record CompleteLessonCommand(int ExpectedVersion, DateTimeOffset ActualStart, DateTimeOffset ActualEnd);
