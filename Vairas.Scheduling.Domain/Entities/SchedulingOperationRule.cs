// EF Core / Npgsql 9+ persistence model generated from Database/Vairas_Scheduling_FINAL.dbml.
// Types in other bounded contexts remain logical IDs only.
namespace Vairas.Scheduling.Domain.Entities;

public sealed class SchedulingOperationRule
{
    public required Guid OperationId { get; set; }
    public required Guid RuleVersionId { get; set; }

    /// <summary>The verified rules an operation was decided by, one row per rule version.</summary>
    public static IReadOnlyList<SchedulingOperationRule> ForVerified(Guid operationId, IEnumerable<RuleVersion> applied)
    {
        return applied
            .Where(rule => rule.VerificationStatus == RuleVerificationStatuses.Verified)
            .Select(rule => rule.Id)
            .Distinct()
            .Select(id => new SchedulingOperationRule { OperationId = operationId, RuleVersionId = id })
            .ToArray();
    }
}
