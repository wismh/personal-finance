using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Finance.Api.Auth;

public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserIdOrNull
    {
        get
        {
            var principal = accessor.HttpContext?.User;
            var value = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(value, out var id) ? id : null;
        }
    }

    public Guid UserId => UserIdOrNull ?? throw new UnauthorizedAccessException("No authenticated user");
}
