namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchedulingRuleService
{
    Task<RuleResponse> GetAsync(Guid school, Guid version, SchedulingActor actor, CancellationToken ct);

    Task<RuleVersionDetail[]> ListVersionsAsync(
        Guid school,
        Guid? ruleId,
        bool effectiveOnly,
        int limit,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<RuleResponse> PublishAsync(
        SchoolRuleRequest request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );
}
