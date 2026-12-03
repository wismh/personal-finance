using Finance.Api.Auth;
using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Finance.Api.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting(RateLimitPolicies.Auth)]
public sealed class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request, ct);
        RefreshCookie.Append(Response, result.RefreshToken, result.RefreshExpiresAt);
        return StatusCode(StatusCodes.Status201Created, result.Response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request, ct);
        RefreshCookie.Append(Response, result.RefreshToken, result.RefreshExpiresAt);
        return result.Response;
    }

    /// <summary>Exchanges the refresh cookie for a new access token and rotates the cookie.</summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken ct)
    {
        try
        {
            var result = await auth.RefreshAsync(Request.Cookies[RefreshCookie.Name], ct);
            RefreshCookie.Append(Response, result.RefreshToken, result.RefreshExpiresAt);
            return result.Response;
        }
        catch
        {
            RefreshCookie.Delete(Response);
            throw;
        }
    }

    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await auth.LogoutAsync(Request.Cookies[RefreshCookie.Name], ct);
        RefreshCookie.Delete(Response);
        return NoContent();
    }
}
