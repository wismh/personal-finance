namespace Finance.Api.Entities;

/// <summary>
/// A refresh token as stored in the database: only the SHA-256 hash of the token is kept.
/// All tokens issued from one login share a <see cref="FamilyId"/>, so a reused token can revoke the whole session.
/// </summary>
public class RefreshToken
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public required string TokenHash { get; set; }
    public Guid FamilyId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public Guid? ReplacedByTokenId { get; set; }

    /// <summary>Maps to PostgreSQL xmin: two concurrent refreshes of the same token cannot both rotate it.</summary>
    public uint Version { get; set; }
}
