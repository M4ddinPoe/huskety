using System.Globalization;
using System.Security.Claims;
using Huskety.Server.Application.Auth;

namespace Huskety.Server.Api.Security;

/// <summary>Uebersetzt zwischen <see cref="AccountIdentity"/> und den Claims einer Anmeldung.</summary>
internal static class AccountClaims
{
    public const string AdminRole = "Admin";
    public const string UserRole = "User";
    public const string MustChangePassword = "huskety:must-change-password";
    public const string SecurityStamp = "huskety:security-stamp";
    public const string SessionId = "huskety:session-id";
    public const string AccessTokenId = "huskety:access-token-id";
    public const string ReadOnly = "huskety:read-only";

    public static ClaimsPrincipal ToPrincipal(AccountIdentity identity, string scheme)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, identity.UserId.ToString("D")),
            new(ClaimTypes.Name, identity.UserName),
            new(ClaimTypes.Role, identity.IsAdmin ? AdminRole : UserRole),
            new(MustChangePassword, identity.MustChangePassword ? "true" : "false"),
            new(SecurityStamp, identity.SecurityStamp),
        };
        if (identity.SessionId is { } sessionId)
        {
            claims.Add(new Claim(SessionId, sessionId.ToString("D")));
        }

        if (identity.AccessTokenId is { } tokenId)
        {
            claims.Add(new Claim(AccessTokenId, tokenId.ToString("D")));
            claims.Add(new Claim(ReadOnly, identity.CanWrite ? "false" : "true"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, scheme, ClaimTypes.Name, ClaimTypes.Role));
    }

    public static Guid? UserId(this ClaimsPrincipal principal) => ReadGuid(principal, ClaimTypes.NameIdentifier);

    public static Guid? SessionIdOf(this ClaimsPrincipal principal) => ReadGuid(principal, SessionId);

    /// <summary>Angemeldet mit einem persoenlichen Zugriffstoken statt einer Sitzung.</summary>
    public static bool IsAccessToken(this ClaimsPrincipal principal) => principal.FindFirst(AccessTokenId) is not null;

    public static bool IsReadOnly(this ClaimsPrincipal principal) => principal.FindFirstValue(ReadOnly) == "true";

    public static bool MustChangePasswordOf(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(MustChangePassword) == "true";

    private static Guid? ReadGuid(ClaimsPrincipal principal, string type) =>
        Guid.TryParse(principal.FindFirstValue(type), CultureInfo.InvariantCulture, out var id) ? id : null;
}
