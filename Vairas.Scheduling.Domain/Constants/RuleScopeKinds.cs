namespace Vairas.Scheduling.Domain.Constants;

/// <summary>What a scheduling rule applies to. The names are stored with the rule.</summary>
public static class RuleScopeKinds
{
    /// <summary>The whole school; such a rule names no resource.</summary>
    public const string School = "School";
    public const string Student = "Student";
    public const string Group = "Group";
    public const string Instructor = "Instructor";
    public const string Vehicle = "Vehicle";
    public const string Branch = "Branch";
}
