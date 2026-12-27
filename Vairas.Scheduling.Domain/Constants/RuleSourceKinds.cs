namespace Vairas.Scheduling.Domain.Constants;

/// <summary>Who a scheduling rule comes from. The names are stored with the rule.</summary>
public static class RuleSourceKinds
{
    /// <summary>The law; the rule belongs to no school.</summary>
    public const string Legal = "Legal";

    /// <summary>A school, for itself.</summary>
    public const string School = "School";
}
