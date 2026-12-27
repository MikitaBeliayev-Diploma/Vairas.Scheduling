using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Models;

/// <summary>One participant from an exact School roster.</summary>
public sealed record Participant(Guid EnrollmentId, Guid StudentId);
