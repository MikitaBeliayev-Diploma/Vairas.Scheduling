using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Models;

public sealed record OutboxStats(long Pending, double OldestAgeSeconds);
