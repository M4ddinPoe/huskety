using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Einstellungen des eigenen Kontos unter /api/v1/account, vorerst nur die Zeitzone.</summary>
internal static class AccountEndpoints
{
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Account");
        group.MapGet(ApiRoutes.Account, GetAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<AccountResponse>();
        group.MapPatch(ApiRoutes.Account, PatchAsync).RequireAuthorization(ApiPolicies.Write)
            .Accepts<AccountPatchRequest>("application/merge-patch+json", "application/json")
            .Produces<AccountResponse>().ProducesValidationProblem();
        return endpoints;
    }

    private static async Task<IResult> GetAsync(ClaimsPrincipal user, IAccountUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.GetAsync(user.ActorOf().UserId, cancellationToken));

    private static async Task<IResult> PatchAsync(
        HttpRequest request, ClaimsPrincipal user, IAccountUseCase useCase, CancellationToken cancellationToken)
    {
        var (body, error) = await TodoResponses.ReadPatchAsync(request, cancellationToken);
        return error ?? TodoResponses.From(await useCase.PatchAsync(user.ActorOf().UserId, body, cancellationToken));
    }
}
