using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Listen unter /api/v1/lists.</summary>
internal static class ListEndpoints
{
    public static IEndpointRouteBuilder MapListEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Lists");
        group.MapGet(ApiRoutes.Lists, ListAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<Page<ListResponse>>().ProducesValidationProblem();
        group.MapGet(ApiRoutes.ListById, GetAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<ListResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.Lists, CreateAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<ListResponse>(StatusCodes.Status201Created).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPatch(ApiRoutes.ListById, PatchAsync).RequireAuthorization(ApiPolicies.Write)
            .Accepts<ListPatchRequest>("application/merge-patch+json", "application/json")
            .Produces<ListResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete(ApiRoutes.ListById, DeleteAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.ListRestore, RestoreAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<ListResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<IResult> ListAsync(
        ClaimsPrincipal user, IListUseCase useCase, CancellationToken cancellationToken, string? cursor = null, int? limit = null) =>
        TodoResponses.From(await useCase.ListAsync(user.ActorOf(), cursor, limit, cancellationToken));

    private static async Task<IResult> GetAsync(
        Guid id, ClaimsPrincipal user, IListUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.GetAsync(user.ActorOf(), id, cancellationToken));

    private static async Task<IResult> CreateAsync(
        CreateListRequest request, ClaimsPrincipal user, IListUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(
            await useCase.CreateAsync(user.ActorOf(), request, cancellationToken),
            list => $"{ApiRoutes.Lists}/{list.Id}");

    private static async Task<IResult> PatchAsync(
        Guid id, HttpRequest request, ClaimsPrincipal user, IListUseCase useCase, CancellationToken cancellationToken)
    {
        var (body, error) = await TodoResponses.ReadPatchAsync(request, cancellationToken);
        return error ?? TodoResponses.From(await useCase.PatchAsync(user.ActorOf(), id, body, cancellationToken));
    }

    private static async Task<IResult> DeleteAsync(
        Guid id, ClaimsPrincipal user, IListUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.DeleteAsync(user.ActorOf(), id, cancellationToken));

    private static async Task<IResult> RestoreAsync(
        Guid id, ClaimsPrincipal user, IListUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.RestoreAsync(user.ActorOf(), id, cancellationToken));
}
