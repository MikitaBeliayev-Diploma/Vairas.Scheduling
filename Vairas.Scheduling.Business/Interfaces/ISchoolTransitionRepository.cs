namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>The changes School Management prepares here before it decides them, and the barrier each school holds meanwhile.</summary>
public interface ISchoolTransitionRepository
{
    /// <summary>
    /// The transition with this identifier. The school is not part of the question; the row-level security of the
    /// database still hides the transitions of other schools.
    /// </summary>
    Task<SchoolTransition?> FindAsync(Guid operationId, CancellationToken ct);

    Task<SchoolTransition?> FindAsync(Guid schoolId, Guid operationId, CancellationToken ct);

    /// <summary>The barrier of the school: the change in progress and the revision below which answers of the school are stale.</summary>
    Task<SchoolBarrier?> FindBarrierAsync(Guid schoolId, CancellationToken ct);

    void Add(SchoolTransition transition);

    void AddBarrier(SchoolBarrier barrier);
}
