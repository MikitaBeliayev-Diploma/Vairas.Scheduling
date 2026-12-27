namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchoolTransitionService
{
    Task<TransitionOutcome> PrepareAsync(SchoolTransitionRequest r, CancellationToken ct);

    Task<TransitionOutcome> TransitionAsync(Guid school, Guid operation, string decision, CancellationToken ct);

    Task<TransitionOutcome> GetOutcomeAsync(Guid school, Guid operation, CancellationToken ct);

    Task<IReadOnlyList<LessonResponse>> ListImpactsAsync(
        Guid school,
        string kind,
        Guid target,
        DateTimeOffset from,
        CancellationToken ct
    );
}
