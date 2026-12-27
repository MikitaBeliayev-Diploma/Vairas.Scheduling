namespace Vairas.Scheduling.Business.Interfaces;

public interface ISchedulingRuleService
{
    Task<SchedulingRuleDto> GetAsync(Guid school, Guid version, SchedulingActor actor, CancellationToken ct);

    Task<SchedulingRuleVersionDto[]> ListVersionsAsync(
        Guid school,
        Guid? ruleId,
        bool effectiveOnly,
        int limit,
        SchedulingActor actor,
        CancellationToken ct
    );

    Task<SchedulingRuleDto> PublishAsync(
        PublishSchedulingRuleCommand request,
        Guid operation,
        SchedulingActor actor,
        CancellationToken ct
    );
}
