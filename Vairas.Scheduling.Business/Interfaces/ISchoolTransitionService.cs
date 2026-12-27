namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchoolTransitionService
{
    Task<SchoolTransitionOutcomeDto> PrepareAsync(PrepareSchoolTransitionCommand r, CancellationToken ct);

    Task<SchoolTransitionOutcomeDto> TransitionAsync(
        Guid school,
        Guid operation,
        string decision,
        CancellationToken ct
    );

    Task<SchoolTransitionOutcomeDto> GetOutcomeAsync(Guid school, Guid operation, CancellationToken ct);

    Task<IReadOnlyList<LessonDto>> ListImpactsAsync(
        Guid school,
        string kind,
        Guid target,
        DateTimeOffset from,
        CancellationToken ct
    );
}
