using Finance.Api.Auth;
using Finance.Api.Common;
using Finance.Api.Data;
using Finance.Api.DTOs;
using Finance.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Finance.Api.Services;

public sealed record AuthResult(AuthResponse Response, string RefreshToken, DateTimeOffset RefreshExpiresAt);

public sealed class AuthService(
    AppDbContext db,
    IPasswordHasher<User> hasher,
    AccessTokenService accessTokens,
    IOptions<JwtSettings> jwt,
    TimeProvider time,
    ILogger<AuthService> logger)
{
    private const string InvalidCredentials = "Невірний email або пароль";
    private const string SessionExpired = "Сесія завершилась, увійдіть знову";

    public async Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw new ConflictException("Користувач з таким email вже існує");

        var user = new User
        {
            Id = Guid.CreateVersion7(),
            Email = email,
            CreatedAt = time.GetUtcNow(),
            Settings = new UserSettings
            {
                BaseCurrency = request.BaseCurrency ?? "UAH",
                TimeZone = request.TimeZone ?? "Europe/Kyiv",
            },
        };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        db.Categories.AddRange(DefaultCategories.For(user.Id));
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is Npgsql.PostgresException { SqlState: Npgsql.PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("Користувач з таким email вже існує");
        }

        return await IssueAsync(user, ct);
    }

    public async Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.Include(u => u.Settings).SingleOrDefaultAsync(u => u.Email == email, ct)
            ?? throw new UnauthorizedException(InvalidCredentials);

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
            throw new UnauthorizedException(InvalidCredentials);
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = hasher.HashPassword(user, request.Password);

        return await IssueAsync(user, ct);
    }

    public async Task<AuthResult> RefreshAsync(string? rawToken, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(rawToken))
            throw new UnauthorizedException(SessionExpired);

        var hash = RefreshTokenPolicy.Hash(rawToken);
        var stored = await db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct)
            ?? throw new UnauthorizedException(SessionExpired);

        var now = time.GetUtcNow();
        var settings = jwt.Value;
        switch (RefreshTokenPolicy.Evaluate(stored, now, TimeSpan.FromSeconds(settings.ReuseGraceSeconds)))
        {
            case RefreshTokenStatus.Active:
                break;
            case RefreshTokenStatus.Reused:
                logger.LogWarning("Refresh token reuse detected for user {UserId}; revoking token family {FamilyId}", stored.UserId, stored.FamilyId);
                await RevokeFamilyAsync(stored.FamilyId, now, ct);
                throw new UnauthorizedException(SessionExpired);
            default:
                throw new UnauthorizedException(SessionExpired);
        }

        var user = await db.Users.Include(u => u.Settings).SingleAsync(u => u.Id == stored.UserId, ct);
        var newRaw = RefreshTokenPolicy.GenerateToken();
        var next = RefreshTokenPolicy.Rotate(stored, RefreshTokenPolicy.Hash(newRaw), now, TimeSpan.FromDays(settings.RefreshTokenDays));
        db.RefreshTokens.Add(next);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new UnauthorizedException(SessionExpired);
        }

        return new AuthResult(BuildResponse(user), newRaw, next.ExpiresAt);
    }

    public async Task LogoutAsync(string? rawToken, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(rawToken))
            return;

        var hash = RefreshTokenPolicy.Hash(rawToken);
        var stored = await db.RefreshTokens.AsNoTracking().SingleOrDefaultAsync(t => t.TokenHash == hash, ct);
        if (stored is not null)
            await RevokeFamilyAsync(stored.FamilyId, time.GetUtcNow(), ct);
    }

    public async Task<UserDto> GetProfileAsync(Guid userId, CancellationToken ct)
    {
        var user = await db.Users.AsNoTracking().Include(u => u.Settings).SingleOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new UnauthorizedException(SessionExpired);
        return ToDto(user);
    }

    public async Task<UserDto> UpdateSettingsAsync(Guid userId, UpdateSettingsRequest request, CancellationToken ct)
    {
        var user = await db.Users.Include(u => u.Settings).SingleOrDefaultAsync(u => u.Id == userId, ct)
            ?? throw new UnauthorizedException(SessionExpired);
        user.Settings.BaseCurrency = request.BaseCurrency;
        user.Settings.TimeZone = request.TimeZone;
        user.Settings.DateFormat = request.DateFormat;
        user.Settings.Theme = request.Theme;
        await db.SaveChangesAsync(ct);
        return ToDto(user);
    }

    private async Task<AuthResult> IssueAsync(User user, CancellationToken ct)
    {
        var raw = RefreshTokenPolicy.GenerateToken();
        var token = RefreshTokenPolicy.Issue(user.Id, RefreshTokenPolicy.Hash(raw), time.GetUtcNow(), TimeSpan.FromDays(jwt.Value.RefreshTokenDays));
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync(ct);
        return new AuthResult(BuildResponse(user), raw, token.ExpiresAt);
    }

    private Task RevokeFamilyAsync(Guid familyId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.FamilyId == familyId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, now), ct);

    private AuthResponse BuildResponse(User user)
    {
        var access = accessTokens.Create(user);
        return new AuthResponse(access.Token, access.ExpiresAt, ToDto(user));
    }

    private static UserDto ToDto(User user) => new(user.Id, user.Email,
        new UserSettingsDto(user.Settings.BaseCurrency, user.Settings.TimeZone, user.Settings.DateFormat, user.Settings.Theme));

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
