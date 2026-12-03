namespace Finance.Api.Auth;

public sealed class JwtSettings
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = "finance-api";
    public string Audience { get; set; } = "finance-web";
    /// <summary>HMAC-SHA256 key, at least 32 bytes. Must come from configuration/secrets outside development.</summary>
    public string SigningKey { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 14;
    /// <summary>
    /// A rotated token presented again within this window is treated as a concurrent refresh (e.g. two tabs)
    /// and rejected without revoking the session. After it, reuse revokes the whole token family.
    /// </summary>
    public int ReuseGraceSeconds { get; set; } = 10;
}
