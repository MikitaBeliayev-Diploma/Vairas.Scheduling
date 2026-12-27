using System.Linq.Expressions;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Vairas.Scheduling.Business.Commands;

/// <summary>Optimistic source revision for an action.</summary>
public sealed record RequestRevisionCommand(int ExpectedRevision);
