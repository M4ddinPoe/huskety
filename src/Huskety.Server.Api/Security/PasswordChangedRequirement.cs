using Microsoft.AspNetCore.Authorization;

namespace Huskety.Server.Api.Security;

/// <summary>Verlangt, dass kein Einmal-Passwort mehr aussteht. Sonst antwortet die API mit 403 und eigenem Problem-Type.</summary>
internal sealed class PasswordChangedRequirement : AuthorizationHandler<PasswordChangedRequirement>, IAuthorizationRequirement
{
    public const string FailureMessage = "password-change-required";

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PasswordChangedRequirement requirement)
    {
        if (context.User.MustChangePasswordOf())
        {
            context.Fail(new AuthorizationFailureReason(this, FailureMessage));
        }
        else
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
