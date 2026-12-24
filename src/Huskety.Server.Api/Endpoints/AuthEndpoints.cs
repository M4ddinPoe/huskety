using System.Globalization;
using Huskety.Contracts;
using Huskety.Server.Application.Auth;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Anmeldung unter /api/v1/auth. Der Login braucht naturgemaess keine Anmeldung.</summary>
internal static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(ApiRoutes.Login, LoginAsync);
        return endpoints;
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
            cancellationToken);
        if (outcome.RetryAfter is { } retryAfter)
        {
            response.Headers.RetryAfter = Math.Ceiling(retryAfter.TotalSeconds).ToString(CultureInfo.InvariantCulture);
            return ProblemResults.Create(
                StatusCodes.Status429TooManyRequests, ProblemTypes.LoginLocked, "Too many failed logins, try again later.");
        }

        return outcome.Result is { } result
            ? Results.Ok(new LoginResponse(result.Token, result.ExpiresAt))
            : ProblemResults.Create(
                StatusCodes.Status401Unauthorized, ProblemTypes.InvalidCredentials, "User name or password is wrong.");
    }
}
