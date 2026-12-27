namespace Vairas.Scheduling.Constants;

/// <summary>Names of the authorization policies. A policy of an internal route has the name of the scope it requires.</summary>
public static class AuthorizationPolicies
{
    /// <summary>A person signed in to Vairas; what they may do is decided by the service for each operation.</summary>
    public const string SchedulingEntry = "SchedulingEntry";
    public const string SourceRead = "scheduling.source.read";
    public const string VehicleGate = "scheduling.vehicle-gate";
    public const string SchoolGate = "scheduling.school-gate";
    public const string NotificationsRead = "scheduling.notifications.read";
    public const string LessonActionsReconcile = "scheduling.lesson-actions.reconcile";

    /// <summary>The scopes a workload may be granted; each of them is a policy of its own.</summary>
    public static readonly string[] WorkloadScopes =
    [
        SourceRead,
        VehicleGate,
        SchoolGate,
        NotificationsRead,
        LessonActionsReconcile,
    ];
}
