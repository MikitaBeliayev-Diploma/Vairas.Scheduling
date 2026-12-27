using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Commands;

/// <summary>Physical completion facts, distinct from credited teaching minutes.</summary>
public sealed record CompleteLessonCommand(int ExpectedVersion, DateTimeOffset ActualStart, DateTimeOffset ActualEnd);
