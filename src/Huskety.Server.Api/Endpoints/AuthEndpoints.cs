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
        CancellationToken cancellationToken)
    {
        var result = await useCase.LoginAsync(
            request.UserName ?? string.Empty,
            request.Password ?? string.Empty,
            cancellationToken);
        return result is null
            ? ProblemResults.Create(
                StatusCodes.Status401Unauthorized, ProblemTypes.InvalidCredentials, "User name or password is wrong.")
            : Results.Ok(new LoginResponse(result.Token, result.ExpiresAt));
    }
}
