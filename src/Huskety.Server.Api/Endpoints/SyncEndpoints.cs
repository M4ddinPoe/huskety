using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Sync;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Abgleich unter /api/v1/sync: erst senden (push), dann abholen (pull).</summary>
internal static class SyncEndpoints
{
    public static IEndpointRouteBuilder MapSyncEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Sync");
        group.MapPost(ApiRoutes.SyncPush, PushAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<PushResponse>().ProducesValidationProblem();
        group.MapGet(ApiRoutes.SyncPull, PullAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<PullResponse>().ProducesValidationProblem();
        return endpoints;
    }

    private static async Task<IResult> PushAsync(
        PushRequest request, ClaimsPrincipal user, ISyncUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.PushAsync(user.ActorOf(), request, cancellationToken));

    private static async Task<IResult> PullAsync(
        ClaimsPrincipal user, ISyncUseCase useCase, CancellationToken cancellationToken, long? cursor = null, int? limit = null) =>
        TodoResponses.From(await useCase.PullAsync(user.ActorOf(), cursor, limit, cancellationToken));
}
