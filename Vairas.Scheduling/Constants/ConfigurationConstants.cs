namespace Vairas.Scheduling.Constants;

/// <summary>Names of configuration sections, keys and environments read by the host.</summary>
public static class ConfigurationConstants
{
    public const string ConnectionStringsSection = "ConnectionStrings";
    public const string AuthenticationSection = "Authentication";
    public const string DependenciesSection = "Dependencies";
    public const string SchedulingSection = "Scheduling";
    public const string OutboxSection = "Outbox";
    public const string InboxSection = "Inbox";

    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    /// <summary>The environment of the automated tests; like Development, it serves the OpenAPI document.</summary>
    public const string TestingEnvironment = "Testing";
}
