namespace Vairas.Scheduling.Business.Utils;

public static class Wire
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    public static string Save<T>(T value)
    {
        return JsonSerializer.Serialize(value, Json);
    }

    /// <summary>The SHA-256 of the stored form of a value, in lower-case hexadecimal.</summary>
    public static string Hash<T>(T value)
    {
        return Convert.ToHexStringLower(
            System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(Save(value)))
        );
    }

    public static T Read<T>(string value)
    {
        return JsonSerializer.Deserialize<T>(value, Json)
            ?? throw new ServiceUnavailableException(FailureReasons.InvalidStoredOutcome);
    }
}
