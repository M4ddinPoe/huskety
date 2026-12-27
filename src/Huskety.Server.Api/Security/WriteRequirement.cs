using Microsoft.AspNetCore.Authorization;

namespace Huskety.Server.Api.Security;

/// <summary>Verlangt das Recht zum Schreiben. Sitzungen duerfen immer schreiben, Tokens nur mit "Lesen und Schreiben".</summary>
internal sealed class WriteRequirement : AuthorizationHandler<WriteRequirement>, IAuthorizationRequirement
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, WriteRequirement requirement)
    {
        if (!context.User.IsReadOnly())
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
