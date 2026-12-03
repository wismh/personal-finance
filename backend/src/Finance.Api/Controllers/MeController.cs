using Finance.Api.Auth;
using Finance.Api.DTOs;
using Finance.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Finance.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/me")]
public sealed class MeController(AuthService auth, ICurrentUser user) : ControllerBase
{
    [HttpGet]
    public Task<UserDto> Get(CancellationToken ct) => auth.GetProfileAsync(user.UserId, ct);

    [HttpPut("settings")]
    public Task<UserDto> UpdateSettings(UpdateSettingsRequest request, CancellationToken ct) =>
        auth.UpdateSettingsAsync(user.UserId, request, ct);
}
