namespace Vairas.Scheduling.Domain.Constants;

/// <summary>The state of a school transition here and of the proof School Management keeps of it.</summary>
public static class TransitionStatuses
{
    public const string Prepared = "Prepared";
    public const string LocalApplied = "LocalApplied";
    public const string Committed = "Committed";
    public const string Aborted = "Aborted";
}
