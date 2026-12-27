namespace Vairas.Scheduling.Controllers.Lessons.Requests;

/// <summary>Audited replacement of physical completion facts.</summary>
public sealed record CorrectIntervalRequest(
    int ExpectedVersion,
    DateTimeOffset ActualStart,
    DateTimeOffset ActualEnd,
    string Reason
);
