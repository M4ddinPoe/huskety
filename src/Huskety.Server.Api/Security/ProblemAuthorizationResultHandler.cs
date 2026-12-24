using Huskety.Contracts;
using Huskety.Server.Api.Endpoints;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;

namespace Huskety.Server.Api.Security;

/// <summary>Beantwortet ein ausstehendes Passwortwechsel-Pflicht mit 403 und stabilem Problem-Type.</summary>
internal sealed class ProblemAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        var passwordChangeRequired = authorizeResult.Forbidden
            && authorizeResult.AuthorizationFailure is { } failure
            && failure.FailureReasons.Any(reason => reason.Message == PasswordChangedRequirement.FailureMessage);
        return passwordChangeRequired
            ? ProblemResults
                .Create(StatusCodes.Status403Forbidden, ProblemTypes.PasswordChangeRequired, "Password must be changed first.")
                .ExecuteAsync(context)
            : _default.HandleAsync(next, context, policy, authorizeResult);
    }
}
