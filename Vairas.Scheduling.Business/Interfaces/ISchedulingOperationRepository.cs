namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The journal of commands: what was asked, by whom, and the answer kept for a repeated call.</summary>
public interface ISchedulingOperationRepository
{
    /// <summary>
    /// The operation with this identifier. The school is not part of the question; the row-level security of the
    /// database still hides the operations of other schools.
    /// </summary>
    Task<SchedulingOperation?> FindAsync(Guid operationId, CancellationToken ct);

    Task<SchedulingOperation?> FindAsync(Guid schoolId, Guid operationId, CancellationToken ct);

    /// <summary>The committed operations of one kind that concerned the scheduling request.</summary>
    Task<IReadOnlyList<SchedulingOperation>> ListCommittedOfRequestAsync(
        Guid schoolId,
        Guid requestId,
        string actionType,
        CancellationToken ct
    );

    void Add(SchedulingOperation operation);

    /// <summary>Records a rule version the operation was checked against.</summary>
    void AddRule(SchedulingOperationRule rule);
}
