using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Commands;

/// <summary>Move the slot without changing participant identity.</summary>
public sealed record RescheduleLessonCommand(
    int ExpectedVersion,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt,
    string Reason
);
