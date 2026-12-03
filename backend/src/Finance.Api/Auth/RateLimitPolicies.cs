namespace Finance.Api.Auth;

public static class RateLimitPolicies
{
    public const string Auth = "auth";
}

public sealed class RateLimitSettings
{
    public const string Section = "RateLimiting";

    /// <summary>Requests per client IP per window on /api/auth/*.</summary>
    public int AuthPermitLimit { get; set; } = 10;
    public int AuthWindowSeconds { get; set; } = 60;
}
