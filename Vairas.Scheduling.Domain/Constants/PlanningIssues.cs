namespace Vairas.Scheduling.Domain.Constants;

/// <summary>
/// What prevents a scheduling request from being planned, as it is stored with the request and shown to its author.
/// An issue is the prefix and a code; a refusal of a dependency becomes the prefix and the code of its reason.
/// </summary>
public static class PlanningIssues
{
    public const string Prefix = "Planning:";
    public const string HorizonExceeded = Prefix + "PLANNING_HORIZON_EXCEEDED";
    public const string InputsIncomplete = Prefix + "PLANNING_INPUTS_INCOMPLETE";
    public const string VehicleNotEligible = Prefix + "VEHICLE_NOT_ELIGIBLE";
    public const string CheckUnavailable = Prefix + "CHECK_UNAVAILABLE";
    public const string ProgrammeOrTrainingNotFound = Prefix + "PROGRAMME_OR_TRAINING_NOT_FOUND";
    public const string EnrollmentNotEligible = Prefix + "ENROLLMENT_NOT_ELIGIBLE";
    public const string TeacherNotCurrent = Prefix + "TEACHER_NOT_CURRENT";

    /// <summary>No timetable satisfies every hard rule. Kept without the prefix: it is the outcome of the request.</summary>
    public const string HardConstraintsUnsatisfied = "HARD_CONSTRAINTS_UNSATISFIED";
}
