namespace Vairas.Scheduling.Integrations;

/// <summary>The address of a service that is configured only where that service is deployed.</summary>
public static class ProviderOrigin
{
    /// <summary>Returns the address when it is an absolute HTTPS one; otherwise the service counts as not configured.</summary>
    public static string Require(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            ? url
            : throw new ServiceUnavailableException(FailureReasons.ProviderNotConfigured);
    }
}
