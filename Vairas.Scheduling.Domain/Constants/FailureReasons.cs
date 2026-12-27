namespace Vairas.Scheduling.Domain.Constants;

/// <summary>
/// Every reason this service refuses or fails for. The code is what the services on the internal routes receive, what
/// the web client finds its text by and what a rejected operation keeps, so it never changes; the sentence is what a
/// person reads.
/// </summary>
public static class FailureReasons
{
    // The request itself is wrong.
    public static readonly FailureReason ValidationFailed = new("VALIDATION_FAILED", "The request is invalid.");
    public static readonly FailureReason InvalidEvent = new("INVALID_EVENT", "The event is malformed.");
    public static readonly FailureReason QueryWindowExceeded = new(
        "QUERY_WINDOW_EXCEEDED",
        "The requested period is empty or longer than 31 days."
    );
    public static readonly FailureReason AllocationQueryLimit = new(
        "ALLOCATION_QUERY_LIMIT",
        "The query covers too many lessons."
    );
    public static readonly FailureReason TimestampPrecisionUnsupported = new(
        "TIMESTAMP_PRECISION_UNSUPPORTED",
        "Times are accepted to the microsecond."
    );
    public static readonly FailureReason CrossMidnightSession = new(
        "CROSS_MIDNIGHT_SESSION",
        "A lesson starts and ends on the same day."
    );
    public static readonly FailureReason FutureActualInterval = new(
        "FUTURE_ACTUAL_INTERVAL",
        "The actual time of a lesson cannot be in the future."
    );
    public static readonly FailureReason DraftIncomplete = new(
        "DRAFT_INCOMPLETE",
        "The scheduling request is missing required inputs."
    );
    public static readonly FailureReason PlanningHorizonExceeded = new(
        "PLANNING_HORIZON_EXCEEDED",
        "The planning period is too long."
    );
    public static readonly FailureReason PlanningLimitExceeded = new(
        "PLANNING_LIMIT_EXCEEDED",
        "The scheduling request covers too many lessons or options."
    );
    public static readonly FailureReason InvalidRecurrence = new("INVALID_RECURRENCE", "The recurrence is invalid.");
    public static readonly FailureReason AmbiguousRecurrenceTime = new(
        "AMBIGUOUS_RECURRENCE_TIME",
        "The recurrence falls on a local time that does not exist or occurs twice."
    );
    public static readonly FailureReason UnknownRecurrenceDemand = new(
        "UNKNOWN_RECURRENCE_DEMAND",
        "The recurrence names a demand that is not in the plan."
    );
    public static readonly FailureReason RecurrenceDemandMismatch = new(
        "RECURRENCE_DEMAND_MISMATCH",
        "The recurrence does not produce as many lessons as its demand needs."
    );
    public static readonly FailureReason InvalidSchoolRule = new("INVALID_SCHOOL_RULE", "The school rule is invalid.");

    // The caller is not identified.
    public static readonly FailureReason AuthenticationRequired = new(
        "AUTHENTICATION_REQUIRED",
        "A bearer token is required."
    );
    public static readonly FailureReason InvalidIdentity = new(
        "INVALID_IDENTITY",
        "A valid user token with a session is required."
    );
    public static readonly FailureReason SessionInvalid = new("SESSION_INVALID", "The user session is invalid.");

    // The caller may not do this, or may not learn that the resource exists.
    public static readonly FailureReason AccessDenied = new("ACCESS_DENIED", "Access denied.");
    public static readonly FailureReason NotFound = new("NOT_FOUND", "Resource not found or not visible.");

    // The command conflicts with what the service holds now.
    public static readonly FailureReason RevisionConflict = new("REVISION_CONFLICT", "The resource has changed.");
    public static readonly FailureReason ResourceUnavailable = new(
        "RESOURCE_UNAVAILABLE",
        "The requested time is not available."
    );
    public static readonly FailureReason BusinessRuleRejected = new(
        "BUSINESS_RULE_REJECTED",
        "The command violates a scheduling rule."
    );
    public static readonly FailureReason IdempotencyKeyReused = new(
        "IDEMPOTENCY_KEY_REUSED",
        "The operation identifier was already used for a different command."
    );
    public static readonly FailureReason CommandPayloadMismatch = new(
        "COMMAND_PAYLOAD_MISMATCH",
        "The operation identifier was already used with a different request."
    );
    public static readonly FailureReason EventIdReused = new(
        "EVENT_ID_REUSED",
        "The event identifier was already used for a different event."
    );
    public static readonly FailureReason RosterChanged = new(
        "ROSTER_CHANGED",
        "The participants of the group have changed."
    );
    public static readonly FailureReason RosterImpactsChanged = new(
        "ROSTER_IMPACTS_CHANGED",
        "The lessons the change affects are not the ones it names."
    );
    public static readonly FailureReason IdentityChanged = new(
        "IDENTITY_CHANGED",
        "The enrollment belongs to another person."
    );
    public static readonly FailureReason SourceStale = new(
        "SOURCE_STALE",
        "The data the command was built on has changed."
    );
    public static readonly FailureReason RuleVersionStale = new(
        "RULE_VERSION_STALE",
        "The scheduling rules have changed."
    );
    public static readonly FailureReason RequestNotSubmitted = new(
        "REQUEST_NOT_SUBMITTED",
        "The scheduling request has not been submitted."
    );
    public static readonly FailureReason RequestConfirmed = new(
        "REQUEST_CONFIRMED",
        "The scheduling request is already confirmed."
    );
    public static readonly FailureReason RequestStale = new("REQUEST_STALE", "The scheduling request is out of date.");
    public static readonly FailureReason ProposalAlreadyGenerated = new(
        "PROPOSAL_ALREADY_GENERATED",
        "The scheduling request already has its proposal."
    );
    public static readonly FailureReason ProposalStale = new("PROPOSAL_STALE", "The proposal is out of date.");
    public static readonly FailureReason PreviewStale = new("PREVIEW_STALE", "The preview is out of date.");
    public static readonly FailureReason ReviewAlreadyResolved = new(
        "REVIEW_ALREADY_RESOLVED",
        "The review is already resolved."
    );
    public static readonly FailureReason FutureLessonsExist = new(
        "FUTURE_LESSONS_EXIST",
        "The resource still has future lessons."
    );
    public static readonly FailureReason EligibilityTransitionConflict = new(
        "ELIGIBILITY_TRANSITION_CONFLICT",
        "Another change of the school is in progress."
    );
    public static readonly FailureReason SchoolDecisionNotFinal = new(
        "SCHOOL_DECISION_NOT_FINAL",
        "The school has not finished deciding the change."
    );

    // The state does not allow the command.
    public static readonly FailureReason AssessmentNotReady = new(
        "ASSESSMENT_NOT_READY",
        "The learner is not ready for the assessment."
    );
    public static readonly FailureReason RequirementNotApplicable = new(
        "REQUIREMENT_NOT_APPLICABLE",
        "The enrollment has no outstanding requirement for this lesson."
    );
    public static readonly FailureReason NoRemainingTrainingDemand = new(
        "NO_REMAINING_TRAINING_DEMAND",
        "Nothing is left to plan."
    );
    public static readonly FailureReason ResultLimitExceeded = new(
        "RESULT_LIMIT_EXCEEDED",
        "The answer would be too large; narrow the query."
    );
    public static readonly FailureReason QueryVolumeExceeded = new(
        "QUERY_VOLUME_EXCEEDED",
        "The query asks for too many time slots."
    );
    public static readonly FailureReason ConfirmationRequired = new(
        "CONFIRMATION_REQUIRED",
        "The command needs a confirmation by the user."
    );
    public static readonly FailureReason ConfirmationInvalid = new(
        "CONFIRMATION_INVALID",
        "The confirmation does not match the command."
    );

    // Another service, or what it answered, cannot be relied on right now.
    public static readonly FailureReason DependencyUnavailable = new(
        "DEPENDENCY_UNAVAILABLE",
        "A dependency is unavailable."
    );
    public static readonly FailureReason AuthorizationExpired = new(
        "AUTHORIZATION_EXPIRED",
        "The authorization of the command has expired; repeat the request."
    );
    public static readonly FailureReason InvalidOwnerEvidence = new(
        "INVALID_OWNER_EVIDENCE",
        "The school gave an answer that cannot be relied on."
    );
    public static readonly FailureReason InvalidRoster = new(
        "INVALID_ROSTER",
        "The school gave a roster that cannot be relied on."
    );
    public static readonly FailureReason InvalidSchoolDecision = new(
        "INVALID_SCHOOL_DECISION",
        "The school gave a decision that does not match the change."
    );
    public static readonly FailureReason InvalidReferenceBasis = new(
        "INVALID_REFERENCE_BASIS",
        "The school gave reference data that cannot be relied on."
    );
    public static readonly FailureReason InvalidVehicleOwnership = new(
        "INVALID_VEHICLE_OWNERSHIP",
        "The vehicle service gave an answer that cannot be relied on."
    );
    public static readonly FailureReason VehicleGateRequired = new(
        "VEHICLE_GATE_REQUIRED",
        "The vehicle cannot be reserved until its service vouches for it."
    );
    public static readonly FailureReason InvalidUserEvidence = new(
        "INVALID_USER_EVIDENCE",
        "The user service gave an answer about another user."
    );
    public static readonly FailureReason OwnerRevisionNotVisible = new(
        "OWNER_REVISION_NOT_VISIBLE",
        "The user service has not caught up with the event yet."
    );
    public static readonly FailureReason UserProfilesUnavailable = new(
        "USER_PROFILES_UNAVAILABLE",
        "The profiles of the user are unavailable."
    );
    public static readonly FailureReason InvalidSessionEvidence = new(
        "INVALID_SESSION_EVIDENCE",
        "The session service gave an answer that cannot be relied on."
    );
    public static readonly FailureReason InvalidRequirementEvidence = new(
        "INVALID_REQUIREMENT_EVIDENCE",
        "The learning service gave an answer that cannot be relied on."
    );
    public static readonly FailureReason TrainingRequirementUnavailable = new(
        "TRAINING_REQUIREMENT_UNAVAILABLE",
        "The training requirement is unavailable."
    );
    public static readonly FailureReason InvalidAssessmentEvidence = new(
        "INVALID_ASSESSMENT_EVIDENCE",
        "The learning service gave assessment evidence that cannot be relied on."
    );
    public static readonly FailureReason AssessmentEvidenceExpired = new(
        "ASSESSMENT_EVIDENCE_EXPIRED",
        "The assessment evidence has expired; repeat the request."
    );
    public static readonly FailureReason PlanningInputsUnavailable = new(
        "PLANNING_INPUTS_UNAVAILABLE",
        "The plan of the programme is unavailable."
    );
    public static readonly FailureReason InvalidPlanningInputs = new(
        "INVALID_PLANNING_INPUTS",
        "The plan of the programme does not fit the scheduling request."
    );
    public static readonly FailureReason RuleVerificationRequired = new(
        "RULE_VERIFICATION_REQUIRED",
        "A mandatory rule has not been verified yet."
    );
    public static readonly FailureReason GenerationLimitReached = new(
        "GENERATION_LIMIT_REACHED",
        "The proposal could not be generated within the limits."
    );
    public static readonly FailureReason PreviewNotAvailable = new(
        "PREVIEW_NOT_AVAILABLE",
        "The preview is not available."
    );
    public static readonly FailureReason LessonActionsDisabled = new(
        "LESSON_ACTIONS_DISABLED",
        "Confirmed lesson actions are switched off."
    );
    public static readonly FailureReason ConfirmedActionsNotConfigured = new(
        "CONFIRMED_ACTIONS_NOT_CONFIGURED",
        "Confirmed lesson actions are not configured."
    );
    public static readonly FailureReason ConfirmationEvidenceUnavailable = new(
        "CONFIRMATION_EVIDENCE_UNAVAILABLE",
        "The confirmation of the command cannot be shown."
    );
    public static readonly FailureReason EligibilityReconciliationPending = new(
        "ELIGIBILITY_RECONCILIATION_PENDING",
        "A change of the school is still being applied."
    );
    public static readonly FailureReason ReservationAuthorityUnavailable = new(
        "RESERVATION_AUTHORITY_UNAVAILABLE",
        "Reservations across schools cannot be checked right now."
    );
    public static readonly FailureReason ProviderNotConfigured = new(
        "PROVIDER_NOT_CONFIGURED",
        "The address of a dependency is not configured."
    );
    public static readonly FailureReason InvalidStoredOutcome = new(
        "INVALID_STORED_OUTCOME",
        "The stored answer of an earlier request cannot be read."
    );

    // The outcome is not known yet.
    public static readonly FailureReason ReconciliationPending = new(
        "RECONCILIATION_PENDING",
        "The outcome of the operation is still being settled; repeat the request."
    );

    /// <summary>
    /// A refusal of the owning service, passed on with the code that service gave: it names a rule of that service,
    /// which this one does not know.
    /// </summary>
    public static FailureReason ReportedByOwner(string code)
    {
        return new FailureReason(code, "The service that owns this data refused the operation.");
    }

    /// <summary>The refusal a rejected operation recorded, answered again when the same operation is repeated.</summary>
    public static FailureReason RecordedRejection(string code)
    {
        return new FailureReason(code, "The operation was refused before and is refused the same way again.");
    }
}
