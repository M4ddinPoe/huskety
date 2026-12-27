using System.Security.Claims;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Security;

internal static class ActorClaims
{
    /// <summary>Wer ruft auf? Die Sitzung (spaeter das Zugriffstoken) ist das "Geraet" in den Zeitstempeln der Aenderungen.</summary>
    public static Actor ActorOf(this ClaimsPrincipal principal) =>
        new(
            principal.UserId() ?? throw new InvalidOperationException("The authenticated principal has no user id."),
            principal.SessionIdOf()?.ToString("D") ?? "api");
}
