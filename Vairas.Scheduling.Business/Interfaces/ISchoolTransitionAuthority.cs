namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchoolTransitionAuthority
{
    Task<SchoolDecision> DecisionAsync(Guid school, Guid operation, CancellationToken ct);
}
