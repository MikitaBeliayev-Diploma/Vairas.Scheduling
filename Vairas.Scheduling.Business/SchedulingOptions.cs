namespace Vairas.Scheduling.Business;

/// <summary>Bound from the "Scheduling" configuration section.</summary>
public sealed class SchedulingOptions
{
    /// <summary>Execution of actions a person confirmed in the assistant (AC-049). On by default; set false to switch the capability off.</summary>
    public bool ConfirmedLessonActionsEnabled { get; set; } = true;
    public bool RealPersonProcessingApproved { get; set; }
    public bool SyntheticMode { get; set; }
    public int MaximumPlanningDays { get; set; } = 90;
    public int MaximumLessons { get; set; } = 100;
    public int MaximumSearchNodes { get; set; } = 100000;
    public int GenerationSeconds { get; set; } = 10;
}
