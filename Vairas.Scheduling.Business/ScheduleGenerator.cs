using System.Diagnostics;
using Vairas.Scheduling.Domain;
using Vairas.Scheduling.Domain.Rules;

namespace Vairas.Scheduling.Business;

public static class ScheduleGenerator
{
    /// <summary>
    /// Codes of the soft preferences that the selected placements leave unsatisfied. Hard rules are never reported here:
    /// a selection that violates one is not a proposal at all.
    /// </summary>
    public static string[] UnmetPreferences(
        int[] selected,
        Session[] options,
        IReadOnlyList<Session> existing,
        IReadOnlyList<RuleVersion> rules,
        Guid school
    )
    {
        var schedule = existing.Concat(selected.Select(i => options[i])).ToArray();
        return new SchedulingRuleEngine()
            .Evaluate(new(school, schedule, rules, true, true, true))
            .Problems.Where(x => x.Severity == "Preference")
            .Select(x => x.Code)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToArray();
    }

    /// <summary>
    /// Why no arrangement exists, in categories that disclose nothing about another school or person (US-005):
    /// too few time options were offered, the offered times are taken, a legal or school limit is reached, or every
    /// lesson fits on its own but they cannot all be placed together. Each demand is tested alone against what is
    /// already reserved, so the answer is bounded by the number of options, not by the search.
    /// </summary>
    public static string[] InfeasibilityReasons(
        LearningPlan plan,
        Session[] options,
        IReadOnlyList<Session> existing,
        IReadOnlyList<RuleVersion> rules,
        Guid school
    )
    {
        var reasons = new SortedSet<string>(StringComparer.Ordinal);
        var engine = new SchedulingRuleEngine();
        var offset = 0;
        foreach (var demand in plan.Demands)
        {
            if (demand.Options.Length < demand.Count)
            {
                reasons.Add("TOO_FEW_TIME_OPTIONS");
            }

            var admissible = 0;
            var taken = false;
            var limited = false;
            for (var i = offset; i < offset + demand.Options.Length; i++)
            {
                var schedule = existing.Append(options[i]).ToArray();
                try
                {
                    SchedulingRules.Overlaps(schedule);
                }
                catch (VairasBaseException)
                {
                    taken = true;
                    continue;
                }
                if (engine.Evaluate(new(school, schedule, rules, true, true, true)).CanCommit)
                {
                    admissible++;
                }
                else
                {
                    limited = true;
                }
            }
            if (admissible < demand.Count && demand.Options.Length >= demand.Count)
            {
                if (taken)
                {
                    reasons.Add("TIME_OPTIONS_UNAVAILABLE");
                }

                if (limited)
                {
                    reasons.Add("RULE_LIMIT_REACHED");
                }
            }
            offset += demand.Options.Length;
        }
        if (reasons.Count == 0)
        {
            reasons.Add("LESSONS_CANNOT_BE_COMBINED");
        }

        return reasons.ToArray();
    }

    public static int[]? Generate(
        LearningPlan plan,
        Session[] options,
        IReadOnlyList<Session> existing,
        IReadOnlyList<RuleVersion> rules,
        Guid school,
        RecurrenceRequest[] recurrences,
        SchedulingOptions limits,
        CancellationToken ct
    )
    {
        var watch = Stopwatch.StartNew();
        var nodes = 0;
        var offset = 0;
        var choices = new List<int[]>();
        foreach (var demand in plan.Demands)
        {
            var eligible = Enumerable
                .Range(offset, demand.Options.Length)
                .OrderBy(i => options[i].StartsAt)
                .ThenBy(i => options[i].TeacherId)
                .ThenBy(i => options[i].VehicleId)
                .ToArray();
            var recurrence = recurrences.SingleOrDefault(x => x.DemandId == demand.DemandId);
            if (recurrence is not null)
            {
                var occurrences = RecurrenceExpander.Expand(
                    recurrence,
                    limits.MaximumPlanningDays,
                    limits.MaximumLessons
                );
                foreach (var start in occurrences)
                {
                    choices.Add(eligible.Where(i => options[i].StartsAt == start).ToArray());
                }

                if (occurrences.Count != demand.Count)
                {
                    throw new BadRequestException(FailureReasons.RecurrenceDemandMismatch);
                }
            }
            else
            {
                for (var i = 0; i < demand.Count; i++)
                {
                    choices.Add(eligible);
                }
            }

            offset += demand.Options.Length;
        }
        if (choices.Count > limits.MaximumLessons)
        {
            throw new BadRequestException(FailureReasons.PlanningLimitExceeded);
        }

        choices = choices.OrderBy(x => x.Length).ToList();
        var chosen = new List<int>();
        var engine = new SchedulingRuleEngine();
        bool Search(int depth)
        {
            ct.ThrowIfCancellationRequested();
            if (++nodes > limits.MaximumSearchNodes || watch.Elapsed.TotalSeconds > limits.GenerationSeconds)
            {
                throw new ServiceUnavailableException(FailureReasons.GenerationLimitReached);
            }

            if (depth == choices.Count)
            {
                return true;
            }

            var ranked = new List<(int Index, int Penalty)>();
            foreach (var index in choices[depth])
            {
                ct.ThrowIfCancellationRequested();
                if (++nodes > limits.MaximumSearchNodes || watch.Elapsed.TotalSeconds > limits.GenerationSeconds)
                {
                    throw new ServiceUnavailableException(FailureReasons.GenerationLimitReached);
                }

                if (chosen.Contains(index))
                {
                    continue;
                }

                var schedule = existing.Concat(chosen.Select(i => options[i])).Append(options[index]).ToArray();
                try
                {
                    SchedulingRules.Overlaps(schedule);
                }
                catch (VairasBaseException)
                {
                    continue;
                }
                var evaluation = engine.Evaluate(new(school, schedule, rules, true, true, true));
                if (evaluation.CanCommit)
                {
                    ranked.Add((index, evaluation.Problems.Count(x => x.Severity == "Preference")));
                }
            }
            foreach (
                var candidate in ranked
                    .OrderBy(x => x.Penalty)
                    .ThenBy(x => options[x.Index].StartsAt)
                    .ThenBy(x => x.Index)
            )
            {
                chosen.Add(candidate.Index);
                if (Search(depth + 1))
                {
                    return true;
                }

                chosen.RemoveAt(chosen.Count - 1);
            }
            return false;
        }
        return Search(0) ? chosen.ToArray() : null;
    }
}
