using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Domain.Accounts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Auth;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// Persoenliche Zugriffstokens unter /api/v1/auth/tokens. Die Verwaltung gibt es nur mit einer Sitzung,
/// nie mit einem Zugriffstoken.
/// </summary>
internal static class AccessTokenEndpoints
{
    public static IEndpointRouteBuilder MapAccessTokenEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Access tokens");
        group.MapGet(ApiRoutes.AccessTokens, ListAsync).RequireAuthorization(ApiPolicies.Interactive)
            .Produces<IEnumerable<AccessTokenResponse>>();
        group.MapPost(ApiRoutes.AccessTokens, CreateAsync).RequireAuthorization(ApiPolicies.Interactive)
            .Produces<CreatedAccessTokenResponse>(StatusCodes.Status201Created).ProducesValidationProblem();
        group.MapDelete(ApiRoutes.AccessTokenById, RevokeAsync).RequireAuthorization(ApiPolicies.Interactive)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<IResult> ListAsync(ClaimsPrincipal user, IAccessTokenUseCase useCase, CancellationToken cancellationToken)
    {
        var list = await useCase.ListAsync(user.UserId() ?? Guid.Empty, cancellationToken);
        return Results.Ok(list.Select(ToResponse));
    }

    private static async Task<IResult> CreateAsync(
        CreateAccessTokenRequest request, ClaimsPrincipal user, IAccessTokenUseCase useCase, CancellationToken cancellationToken)
    {
        if (!TryParseAccess(request.Access, out var right))
        {
            return Invalid("access");
        }

        var result = await useCase.CreateAsync(
            user.UserId() ?? Guid.Empty, request.Name, right, request.ExpiresAt, cancellationToken);
        return result.Summary is { } summary
            ? Results.Created($"{ApiRoutes.AccessTokens}/{summary.Id:D}", new CreatedAccessTokenResponse(result.Token!, ToResponse(summary)))
            : Invalid(result.InvalidField ?? "name");
    }

    private static async Task<IResult> RevokeAsync(
        Guid id, ClaimsPrincipal user, IAccessTokenUseCase useCase, CancellationToken cancellationToken) =>
        await useCase.RevokeAsync(user.UserId() ?? Guid.Empty, id, cancellationToken)
            ? Results.NoContent()
            : ProblemResults.Create(StatusCodes.Status404NotFound, ProblemTypes.NotFound, "Access token not found.");

    private static bool TryParseAccess(string? access, out AccessRight right)
    {
        right = AccessRight.Read;
        switch (access)
        {
            case null or AccessLevels.Read:
                return true;
            case AccessLevels.ReadWrite:
                right = AccessRight.ReadWrite;
                return true;
            default:
                return false;
        }
    }

    private static IResult Invalid(string field) => Results.ValidationProblem(
        new Dictionary<string, string[]> { [field] = ["invalid"] }, type: ProblemTypes.Validation);

    private static AccessTokenResponse ToResponse(AccessTokenSummary summary) => new(
        summary.Id,
        summary.Name,
        summary.Right == AccessRight.ReadWrite ? AccessLevels.ReadWrite : AccessLevels.Read,
        summary.CreatedAt,
        summary.LastUsedAt,
        summary.ExpiresAt);
}
