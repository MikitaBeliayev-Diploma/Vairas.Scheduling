namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The commands of Vehicle Management that were already answered, kept for a repeated call.</summary>
public interface IGateCommandRepository
{
    /// <summary>
    /// The command with this identifier. The school is not part of the question; the row-level security of the
    /// database still hides the commands of other schools.
    /// </summary>
    Task<GateCommand?> FindAsync(Guid operationId, CancellationToken ct);

    Task<GateCommand?> FindAsync(Guid schoolId, Guid operationId, CancellationToken ct);

    void Add(GateCommand command);
}
