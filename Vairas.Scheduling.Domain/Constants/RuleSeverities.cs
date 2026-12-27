namespace Vairas.Scheduling.Domain.Constants;

/// <summary>How strictly a scheduling rule binds: a hard rule forbids a lesson, a preference only ranks the choices.</summary>
public static class RuleSeverities
{
    public const string Hard = "Hard";
    public const string Preference = "Preference";
}
