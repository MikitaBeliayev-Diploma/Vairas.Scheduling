namespace Vairas.Scheduling.Constants;

/// <summary>
/// Machine-readable codes returned in the <c>code</c> field of a problem response on public routes. A refusal of the
/// service gets the code of its kind (see <c>ExceptionExtensions</c>) and names its reason beside it. The codes of
/// the reasons are data and live in <c>FailureReasons</c>; internal routes answer them to the calling service.
/// </summary>
public static class ApiErrorCodes
{
    public const string AccessDenied = "ACCESS_DENIED";
    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";
    public const string BusinessRuleRejected = "BUSINESS_RULE_REJECTED";
    public const string DependencyUnavailable = "DEPENDENCY_UNAVAILABLE";
    public const string HttpError = "HTTP_ERROR";
    public const string InternalError = "INTERNAL_ERROR";
    public const string NotFound = "NOT_FOUND";

    /// <summary>The command was accepted earlier and its outcome is not known yet; the answer is 202.</summary>
    public const string OperationPending = "OPERATION_PENDING";
    public const string RateLimitExceeded = "RATE_LIMIT_EXCEEDED";
    public const string ResourceConflict = "RESOURCE_CONFLICT";
    public const string ValidationFailed = "VALIDATION_FAILED";
}
