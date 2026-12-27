namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>Rolls back on disposal unless it was committed. What was read inside it is not changed afterwards.</summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    /// <summary>Sends the pending changes to the database without committing, so that later statements see them.</summary>
    Task SaveChangesAsync(CancellationToken ct);

    /// <summary>Saves the pending changes and commits.</summary>
    Task CommitAsync(CancellationToken ct);
}
