namespace Vairas.Scheduling.Domain.Constants;

/// <summary>What School Management is about to change when it asks whether lessons depend on it.</summary>
public static class TransitionTargetKinds
{
    public const string School = "School";
    public const string Branch = "Branch";
    public const string Group = "Group";
    public const string Enrollment = "Enrollment";
    public const string Membership = "Membership";
    public const string Teacher = "Teacher";
}
