using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using WhenAll.Domain.Exceptions;

namespace WhenAll.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!int.TryParse(raw, out var userId) || userId <= 0)
            throw new UnauthorizedLoginException("Invalid authentication token.");

        return userId;
    }
}
