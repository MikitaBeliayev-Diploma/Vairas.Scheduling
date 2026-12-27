using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Commands;

/// <summary>Audited replacement of physical completion facts.</summary>
public sealed record CorrectLessonIntervalCommand(
    int ExpectedVersion,
    DateTimeOffset ActualStart,
    DateTimeOffset ActualEnd,
    string Reason
);
