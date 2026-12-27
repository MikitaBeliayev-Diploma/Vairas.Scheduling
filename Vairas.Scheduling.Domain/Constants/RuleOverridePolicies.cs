namespace Vairas.Scheduling.Domain.Constants;

/// <summary>Who may change a scheduling rule: nobody, or the school that owns it.</summary>
public static class RuleOverridePolicies
{
    public const string Locked = "Locked";
    public const string SchoolEditable = "SchoolEditable";
}
