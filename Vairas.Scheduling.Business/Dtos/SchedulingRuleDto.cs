using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Dtos;

/// <summary>Published immutable school rule version.</summary>
public sealed record SchedulingRuleDto(Guid RuleVersionId, Guid RuleId, int Revision, string Status);
