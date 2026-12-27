namespace Vairas.Scheduling.Domain.Constants;

/// <summary>The commands the operation journal records. The names are stored with the operation and never change.</summary>
public static class OperationActions
{
    public const string CreateLesson = "CreateLesson";
    public const string Reschedule = "Reschedule";
    public const string Cancel = "Cancel";
    public const string CompleteLesson = "CompleteLesson";
    public const string CorrectActualInterval = "CorrectActualInterval";
    public const string ChangeGroup = "ChangeGroup";
    public const string CreateAssessment = "CreateAssessment";
    public const string CancelAssessment = "CancelAssessment";
    public const string CreateDraft = "CreateDraft";
    public const string ReviseDraft = "ReviseDraft";
    public const string SubmitRequest = "SubmitRequest";
    public const string GenerateProposal = "GenerateProposal";
    public const string ConfirmSchedule = "ConfirmSchedule";
    public const string PublishRule = "PublishRule";
}
