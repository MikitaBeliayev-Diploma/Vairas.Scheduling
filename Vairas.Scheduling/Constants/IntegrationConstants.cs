namespace Vairas.Scheduling.Constants;

/// <summary>
/// Outgoing calls and messages: the HTTP client the calls share, the routes that are called and the fixed values
/// sent or expected. A route whose name ends with <c>Format</c> has placeholders and is filled in with
/// <c>string.Format</c>.
/// </summary>
public static class IntegrationConstants
{
    /// <summary>The name does not change: the tests of several repositories put their own handler under it.</summary>
    public const string DependenciesClientName = "dependencies";
    public static readonly TimeSpan DependencyTimeout = TimeSpan.FromSeconds(5);

    /// <summary>For how long, in seconds, a checked session is trusted; never longer than the session itself.</summary>
    public const int ActorTrustSeconds = 30;

    /// <summary>The longest refusal of an owner, in characters, that is still read for its code.</summary>
    public const int RefusalMaxLength = 4096;
    public const string RefusalCodePattern = "^[A-Z][A-Z_]{2,63}$";

    // Authentication
    public const string TokenPath = "connect/token";
    public const string SessionValidationPath = "internal/v1/sessions/validate";

    /// <summary>A token is asked for again this many seconds before it expires and is never kept longer than an hour.</summary>
    public const int TokenRenewalSeconds = 30;
    public const int TokenMaxLifetimeSeconds = 3600;

    // User Management
    public const string SelfProfilePath = "api/v1/users/me";
    public const string AssistantActorPath = "internal/v1/profiles/assistant-actor";
    public const string UserRoleProfilesPathFormat = "internal/v1/users/{0:D}/role-profiles";
    public const string ActiveUserStatus = "Active";

    // School Management
    public const string SchoolSnapshotPath = "internal/v1/scheduling/snapshots";
    public const string SchoolAccessPathFormat = "internal/v1/scheduling/access?schoolId={0:D}&actorUserId={1:D}";
    public const string PlanningReferencesPath = "internal/v1/scheduling/planning-references";
    public const string SchoolRuleScopePath = "internal/v1/scheduling/rule-scope";
    public const string SchoolDecisionPathFormat = "internal/v1/scheduling/coordination/{0:D}?schoolId={1:D}";

    // Vehicle Management
    public const string VehicleOwnershipPathFormat = "internal/v1/vehicles/{0:D}/ownership?schoolId={1:D}";
    public const string VehicleEligibilityPathFormat =
        "internal/v1/vehicles/{0:D}/scheduling-eligibility?schoolId={1:D}&branchId={2:D}&teacherId={3:D}&category={4}";
    public const string VehicleRuleScopePathFormat = "internal/v1/vehicles/{0:D}/rule-scope";

    // Learning Tracking
    public const string PlanningInputsPath = "internal/v1/scheduling/planning-inputs";
    public const string AssessmentEvidencePath = "internal/v1/scheduling/assessment-evidence";
    public const string TrainingRequirementPath = "internal/v1/scheduling/training-requirement";

    // Chat
    public const string LessonAuthorizationPath = "internal/v1/chat/lesson-authorizations/validate";

    // Service Bus: the events this service publishes
    public const string EventProducer = "scheduling";
    public const int EventVersion = 1;
    public const string EventContentType = "application/json";

    // Service Bus: the event of User Management this service consumes
    public const string UserDeactivatedEventType = "UserDeactivated";
    public const string UserEventProducer = "user";

    /// <summary>Why a message that cannot be processed is set aside.</summary>
    public const string EventRejectedReason = "SchedulingEventRejected";

    // The headers of an event envelope, as every Vairas service names them.
    public const string EventIdProperty = "eventId";
    public const string EventTypeProperty = "eventType";
    public const string EventVersionProperty = "eventVersion";
    public const string OccurredAtProperty = "occurredAt";
    public const string ProducerProperty = "producer";
    public const string AggregateIdProperty = "aggregateId";
    public const string AggregateVersionProperty = "aggregateVersion";
    public const string CorrelationIdProperty = "correlationId";
}
