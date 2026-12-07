namespace ApplyTrack.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "ApplyTrack";

    public string Audience { get; set; } = "ApplyTrack";

    /// <summary>HMAC signing key. Development value lives in appsettings.Development.json only.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 120;
}
