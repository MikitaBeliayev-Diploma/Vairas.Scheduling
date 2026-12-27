namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>One database transaction across the repositories. Only one is open at a time.</summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Opens a transaction that sees only the rows of the school and the rows that belong to no school. A writing
    /// transaction also waits for every other writer of the service, so no two commands allocate at the same time.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(Guid schoolId, bool write, CancellationToken ct);

    /// <summary>
    /// Opens a transaction for the rows that belong to no school: the events of other services that were already
    /// processed. It sees no row of any school.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginSharedTransactionAsync(bool write, CancellationToken ct);
}
