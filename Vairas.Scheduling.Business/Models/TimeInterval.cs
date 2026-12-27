using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Models;

/// <summary>Half-open UTC interval.</summary>
public sealed record TimeInterval(DateTimeOffset StartsAt, DateTimeOffset EndsAt);
