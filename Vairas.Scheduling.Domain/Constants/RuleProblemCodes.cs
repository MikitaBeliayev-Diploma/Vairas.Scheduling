namespace Vairas.Scheduling.Domain.Constants;

/// <summary>The problems of the rule engine that the services act on. A code that only reaches the caller stays where it is reported.</summary>
public static class RuleProblemCodes
{
    public const string UnverifiedMandatoryRule = "UNVERIFIED_MANDATORY_RULE";
    public const string UnsupportedRule = "UNSUPPORTED_RULE";
    public const string InvalidRule = "INVALID_RULE";
    public const string UnverifiedMarker = "UNVERIFIED";
}
