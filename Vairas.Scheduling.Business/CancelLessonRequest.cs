using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business;

/// <summary>Cancel a resource allocation.</summary>
public sealed record CancelLessonRequest(int ExpectedVersion, string Reason);
