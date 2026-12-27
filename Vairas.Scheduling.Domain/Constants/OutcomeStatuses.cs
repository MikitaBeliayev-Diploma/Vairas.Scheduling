namespace Vairas.Scheduling.Domain.Constants;

/// <summary>How a command of another service ended: carried out or refused.</summary>
public static class OutcomeStatuses
{
    public const string Committed = "Committed";
    public const string Rejected = "Rejected";
}
