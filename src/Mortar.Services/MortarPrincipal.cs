using System.Globalization;
using System.Security.Claims;
using Mortar.Domain;

namespace Mortar.Services;

/// <summary>
/// The signed-in user as claims: what the cookie carries. The name identifier is Mortar's user id, not the provider's.
/// </summary>
public static class MortarPrincipal
{
    public const string AvatarClaimType = "picture";

    private const string AuthenticationType = "Mortar";

    public static ClaimsPrincipal Create(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        List<Claim> claims =
        [
            new(ClaimTypes.NameIdentifier, user.Id.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Email, user.Email)
        ];

        if (!string.IsNullOrEmpty(user.AvatarUrl))
        {
            claims.Add(new(AvatarClaimType, user.AvatarUrl));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, AuthenticationType));
    }

    /// <summary>
    /// Returns Mortar's user id, or <c>null</c> when nobody is signed in.
    /// </summary>
    public static int? GetUserId(this ClaimsPrincipal principal)
    {
        ArgumentNullException.ThrowIfNull(principal);

        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        return int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : null;
    }
}