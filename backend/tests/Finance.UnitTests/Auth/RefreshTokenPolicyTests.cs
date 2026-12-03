using Finance.Api.Auth;
using Finance.Api.Entities;

namespace Finance.UnitTests.Auth;

public sealed class RefreshTokenPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(14);
    private static readonly TimeSpan Grace = TimeSpan.FromSeconds(10);

    private static RefreshToken Fresh() => RefreshTokenPolicy.Issue(Guid.NewGuid(), "hash-1", Now, Lifetime);

    [Fact]
    public void New_token_is_active_until_it_expires()
    {
        var token = Fresh();

        Assert.Equal(RefreshTokenStatus.Active, RefreshTokenPolicy.Evaluate(token, Now.AddDays(13), Grace));
        Assert.Equal(RefreshTokenStatus.Expired, RefreshTokenPolicy.Evaluate(token, Now.AddDays(14), Grace));
    }

    [Fact]
    public void Rotation_keeps_family_revokes_current_and_links_successor()
    {
        var current = Fresh();
        var later = Now.AddMinutes(30);

        var next = RefreshTokenPolicy.Rotate(current, "hash-2", later, Lifetime);

        Assert.Equal(current.FamilyId, next.FamilyId);
        Assert.Equal(current.UserId, next.UserId);
        Assert.Equal(later + Lifetime, next.ExpiresAt);
        Assert.Equal(later, current.RevokedAt);
        Assert.Equal(next.Id, current.ReplacedByTokenId);
        Assert.Equal(RefreshTokenStatus.Active, RefreshTokenPolicy.Evaluate(next, later, Grace));
    }

    [Fact]
    public void Rotated_token_presented_again_after_grace_is_reuse()
    {
        var current = Fresh();
        RefreshTokenPolicy.Rotate(current, "hash-2", Now, Lifetime);

        Assert.Equal(RefreshTokenStatus.ConcurrentRefresh, RefreshTokenPolicy.Evaluate(current, Now.AddSeconds(5), Grace));
        Assert.Equal(RefreshTokenStatus.Reused, RefreshTokenPolicy.Evaluate(current, Now.AddSeconds(11), Grace));
    }

    [Fact]
    public void Logged_out_token_is_revoked_not_reused()
    {
        var token = Fresh();
        token.RevokedAt = Now;

        Assert.Equal(RefreshTokenStatus.Revoked, RefreshTokenPolicy.Evaluate(token, Now.AddMinutes(1), Grace));
    }

    [Fact]
    public void Revoked_token_cannot_be_rotated()
    {
        var token = Fresh();
        token.RevokedAt = Now;

        Assert.Throws<InvalidOperationException>(() => RefreshTokenPolicy.Rotate(token, "hash-2", Now, Lifetime));
    }

    [Fact]
    public void Generated_tokens_are_unique_and_hash_is_stable_sha256_hex()
    {
        var a = RefreshTokenPolicy.GenerateToken();
        var b = RefreshTokenPolicy.GenerateToken();

        Assert.NotEqual(a, b);
        Assert.DoesNotContain('+', a);
        Assert.Equal(RefreshTokenPolicy.Hash(a), RefreshTokenPolicy.Hash(a));
        Assert.Equal(64, RefreshTokenPolicy.Hash(a).Length);
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", RefreshTokenPolicy.Hash("abc"));
    }
}
