namespace Vairas.Scheduling.Business.Interfaces;

/// <summary>Scheduling rules: the legal baseline, which belongs to no school, and the rules a school published.</summary>
public interface ISchedulingRuleVersionRepository
{
    /// <summary>A version of a rule of the school; the legal baseline is not found this way.</summary>
    Task<SchedulingRuleVersion?> FindAsync(Guid schoolId, Guid ruleVersionId, CancellationToken ct);

    /// <summary>Every version of the rules of the school and of the legal baseline.</summary>
    Task<IReadOnlyList<SchedulingRuleVersion>> ListApplicableAsync(Guid schoolId, CancellationToken ct);

    /// <summary>The versions of one rule among the rules of the school and the legal baseline.</summary>
    Task<IReadOnlyList<SchedulingRuleVersion>> ListApplicableAsync(Guid schoolId, Guid ruleId, CancellationToken ct);

    /// <summary>
    /// Every version of the rule. The school is not part of the question; the row-level security of the database
    /// still hides the rules of other schools.
    /// </summary>
    Task<IReadOnlyList<SchedulingRuleVersion>> ListRevisionsAsync(Guid ruleId, CancellationToken ct);

    void Add(SchedulingRuleVersion version);
}
