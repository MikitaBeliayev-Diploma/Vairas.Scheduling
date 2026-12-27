namespace Vairas.Scheduling.Constants;

/// <summary>Authentication scheme names and the token claims the service reads.</summary>
public static class SecurityConstants
{
    /// <summary>Chooses <see cref="UserScheme"/> or <see cref="WorkloadScheme"/> from the route.</summary>
    public const string EntryScheme = "Entry";
    public const string UserScheme = "User";
    public const string WorkloadScheme = "Workload";
    public const string BearerScheme = "Bearer";
    public const string BearerPrefix = "Bearer ";

    public const string SubjectClaim = "sub";
    public const string SessionIdClaim = "sid";
    public const string ScopeClaim = "scope";
    public const string ExpiryClaim = "exp";

    /// <summary>The name under which the shared ReadPreviewV1 policy knows this service.</summary>
    public const string DelegationServiceName = "scheduling";

    /// <summary>How far the clocks of the token issuer and of this service may differ.</summary>
    public static readonly TimeSpan ClockSkew = TimeSpan.FromSeconds(30);
}
