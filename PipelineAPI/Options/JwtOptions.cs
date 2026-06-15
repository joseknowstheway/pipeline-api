namespace PipelineAPI.Options;

/// <summary>
/// Strongly-typed JWT settings, bound from the "Jwt" configuration section via
/// the options pattern. Keeps magic strings and config keys out of the services.
/// </summary>
public class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
}
