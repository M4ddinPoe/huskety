using System.Globalization;
using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Auth;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Anmeldung unter /api/v1/auth. Der Login braucht naturgemaess keine Anmeldung.</summary>
internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(ApiRoutes.Login, LoginAsync);
        endpoints.MapPost(ApiRoutes.ChangePassword, ChangePasswordAsync).RequireAuthorization(ApiPolicies.Session);
        endpoints.MapGet(ApiRoutes.Me, Me).RequireAuthorization(ApiPolicies.User);
        endpoints.MapGet(ApiRoutes.Sessions, ListSessionsAsync).RequireAuthorization(ApiPolicies.Interactive);
        endpoints.MapDelete(ApiRoutes.SessionById, EndSessionAsync).RequireAuthorization(ApiPolicies.Interactive);
        endpoints.MapPost(ApiRoutes.Logout, LogoutAsync).RequireAuthorization(ApiPolicies.Session);
        return endpoints;
    }

    private static async Task<IResult> ListSessionsAsync(
        ClaimsPrincipal user, ISessionManagementUseCase useCase, CancellationToken cancellationToken)
    {
        var list = await useCase.ListAsync(user.UserId() ?? Guid.Empty, user.SessionIdOf(), cancellationToken);
        return Results.Ok(list.Select(session => new SessionResponse(
            session.Id, session.DeviceName, session.CreatedAt, session.LastUsedAt, session.Current)));
    }

    private static async Task<IResult> EndSessionAsync(
        Guid id, ClaimsPrincipal user, ISessionManagementUseCase useCase, CancellationToken cancellationToken)
    {
        var ended = await useCase.EndAsync(user.UserId() ?? Guid.Empty, id, cancellationToken);
        return ended ? Results.NoContent() : Results.NotFound();
    }

    private static async Task<IResult> LogoutAsync(
        ClaimsPrincipal user, ISessionManagementUseCase useCase, CancellationToken cancellationToken)
    {
        if (user.SessionIdOf() is { } sessionId)
        {
            await useCase.EndAsync(user.UserId() ?? Guid.Empty, sessionId, cancellationToken);
        }

        return Results.NoContent();
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        ILoginUseCase useCase,
        HttpResponse response,
        CancellationToken cancellationToken)
    {
        var outcome = await useCase.LoginAsync(
            request.UserName ?? string.Empty,
            request.Password ?? string.Empty,
            request.DeviceName,
            cancellationToken);
        if (outcome.RetryAfter is { } retryAfter)
        {
            response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            return ProblemResults.Create(
                StatusCodes.Status429TooManyRequests, ProblemTypes.LoginLocked, "Too many failed logins, try again later.");
        }

        return outcome.Result is { } result
            ? Results.Ok(new LoginResponse(result.Token, result.ExpiresAt, result.MustChangePassword))
            : ProblemResults.Create(
                StatusCodes.Status401Unauthorized, ProblemTypes.InvalidCredentials, "User name or password is wrong.");
    }

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request,
        ClaimsPrincipal user,
        IPasswordChangeUseCase useCase,
        CancellationToken cancellationToken)
    {
        var outcome = await useCase.ChangeAsync(
            user.UserId() ?? Guid.Empty,
            user.SessionIdOf(),
            request.CurrentPassword ?? string.Empty,
            request.NewPassword ?? string.Empty,
            cancellationToken);
        return outcome switch
        {
            PasswordChangeOutcome.Changed => Results.NoContent(),
            PasswordChangeOutcome.NewPasswordInvalid => ProblemResults.Create(
                StatusCodes.Status400BadRequest, ProblemTypes.Validation, "New password is not valid."),
            PasswordChangeOutcome.TooManyAttempts => ProblemResults.Create(
                StatusCodes.Status429TooManyRequests, ProblemTypes.LoginLocked, "Too many failed attempts, try again later."),
            _ => ProblemResults.Create(
                StatusCodes.Status400BadRequest, ProblemTypes.InvalidCredentials, "Current password is wrong."),
        };
    }

    private static IResult Me(ClaimsPrincipal user) =>
        Results.Ok(new MeResponse(user.Identity?.Name ?? string.Empty, user.IsInRole(AccountClaims.AdminRole)));
}
