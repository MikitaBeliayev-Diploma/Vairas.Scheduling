namespace Vairas.Scheduling.Integrations;

/// <summary>The answer of the token endpoint of the Authentication service.</summary>
public sealed record WorkloadTokenResponse(
    [property: JsonPropertyName("access_token")] string AccessToken,
    [property: JsonPropertyName("token_type")] string TokenType,
    [property: JsonPropertyName("expires_in")] int ExpiresIn
);
