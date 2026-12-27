using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business;

/// <summary>Optimistic source revision for an action.</summary>
public sealed record RevisionRequest(int ExpectedRevision);
