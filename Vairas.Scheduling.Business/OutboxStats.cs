using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business;

public sealed record OutboxStats(long Pending, double OldestAgeSeconds);
