using System.Security.Cryptography;
using System.Text;
using Finance.Api.Entities;

namespace Finance.Api.Auth;

public enum RefreshTokenStatus
{
    Active,
    Expired,
    /// <summary>Revoked by logout or by reuse detection.</summary>
    Revoked,
    /// <summary>Already rotated and presented again shortly after: a concurrent refresh, not an attack.</summary>
    ConcurrentRefresh,
    /// <summary>Already rotated and presented again later: treat as theft and revoke the family.</summary>
    Reused,
}

/// <summary>Pure refresh-token rules: evaluation, rotation and token hashing. No I/O.</summary>
public static class RefreshTokenPolicy
{
    public static RefreshTokenStatus Evaluate(RefreshToken token, DateTimeOffset now, TimeSpan reuseGrace)
    {
        if (token.RevokedAt is { } revokedAt)
        {
            if (token.ReplacedByTokenId is null)
                return RefreshTokenStatus.Revoked;
            return now - revokedAt <= reuseGrace ? RefreshTokenStatus.ConcurrentRefresh : RefreshTokenStatus.Reused;
        }

        return now >= token.ExpiresAt ? RefreshTokenStatus.Expired : RefreshTokenStatus.Active;
    }

    /// <summary>Marks <paramref name="current"/> as replaced and returns its successor in the same family.</summary>
    public static RefreshToken Rotate(RefreshToken current, string newTokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        if (current.RevokedAt is not null)
            throw new InvalidOperationException("A revoked token cannot be rotated.");

        var next = new RefreshToken
        {
            Id = Guid.CreateVersion7(),
            UserId = current.UserId,
            FamilyId = current.FamilyId,
            TokenHash = newTokenHash,
            CreatedAt = now,
            ExpiresAt = now + lifetime,
        };
        current.RevokedAt = now;
        current.ReplacedByTokenId = next.Id;
        return next;
    }

    public static RefreshToken Issue(Guid userId, string tokenHash, DateTimeOffset now, TimeSpan lifetime) => new()
    {
        Id = Guid.CreateVersion7(),
        UserId = userId,
        FamilyId = Guid.CreateVersion7(),
        TokenHash = tokenHash,
        CreatedAt = now,
        ExpiresAt = now + lifetime,
    };

    public static string GenerateToken() => Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
