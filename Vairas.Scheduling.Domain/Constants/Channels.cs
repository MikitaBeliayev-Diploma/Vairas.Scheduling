namespace Vairas.Scheduling.Domain.Constants;

/// <summary>Through what a command reached the service. The names are stored with the operation.</summary>
public static class Channels
{
    /// <summary>A person working in the web application.</summary>
    public const string Web = "Web";

    /// <summary>The assistant, executing an action the person confirmed.</summary>
    public const string Mcp = "MCP";

    /// <summary>Another Vairas service.</summary>
    public const string Internal = "Internal";

    /// <summary>The only workload that may act through <see cref="Mcp"/>.</summary>
    public const string McpServerWorkload = "mcp-server";
}
