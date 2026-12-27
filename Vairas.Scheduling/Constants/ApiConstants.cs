namespace Vairas.Scheduling.Constants;

/// <summary>Names that are part of the HTTP contract: headers, path prefixes, problem fields and problem titles.</summary>
public static class ApiConstants
{
    public const string IdempotencyKeyHeader = "Idempotency-Key";
    public const string CorrelationIdHeader = "X-Correlation-ID";

    /// <summary>On an internal route a workload passes the token of the user it acts for in this header.</summary>
    public const string DelegatedAuthorizationHeader = "X-User-Authorization";

    /// <summary>Routes other services call. They answer the code of the reason; public routes answer the code of its kind.</summary>
    public const string InternalPathPrefix = "/internal";
    public const string HealthPathPrefix = "/health";

    /// <summary>The route value that names the school of a request.</summary>
    public const string SchoolIdRouteValue = "schoolId";

    public const string ProblemContentType = "application/problem+json";
    public const string ProblemCodeField = "code";
    public const string ProblemCorrelationIdField = "correlationId";
    public const string ProblemReasonField = "reason";

    public const string InvalidRequestTitle = "The request is invalid.";
    public const string RequestNotCompletedTitle = "The request could not be completed.";
    public const string AuthenticationRequiredTitle = "Authentication required.";
    public const string AccessDeniedTitle = "Access denied.";
    public const string QueryLimitExceededTitle = "Query limit exceeded.";
    public const string UnexpectedErrorTitle = "An unexpected error occurred.";

    /// <summary>The name the correlation ID of a request is kept under: in the request items and in the log scope.</summary>
    public const string CorrelationIdItem = "CorrelationId";
}
