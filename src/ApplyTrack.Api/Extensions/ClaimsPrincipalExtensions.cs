using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ApplyTrack.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// The signed-in user's id, taken from the "sub" claim of the validated JWT.
    /// Controllers use it as the filter for every query.
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(value, out var userId))
        {
            throw new InvalidOperationException("The authenticated principal has no valid 'sub' claim.");
        }

        return userId;
    }
}
