using Microsoft.AspNetCore.Authorization;

namespace Huskety.Server.Api.Security;

/// <summary>
/// Verlangt eine Sitzung. Persoenliche Zugriffstokens erreichen weder die Token-Verwaltung
/// noch die Passwortaenderung oder die Sitzungsliste.
/// </summary>
internal sealed class SessionOnlyRequirement : AuthorizationHandler<SessionOnlyRequirement>, IAuthorizationRequirement
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, SessionOnlyRequirement requirement)
    {
        if (!context.User.IsAccessToken())
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
