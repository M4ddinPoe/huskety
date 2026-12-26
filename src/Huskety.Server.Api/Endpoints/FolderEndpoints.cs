using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Ordner unter /api/v1/folders.</summary>
internal static class FolderEndpoints
{
    public static IEndpointRouteBuilder MapFolderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Folders");
        group.MapGet(ApiRoutes.Folders, ListAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<Page<FolderResponse>>().ProducesValidationProblem();
        group.MapGet(ApiRoutes.FolderById, GetAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<FolderResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.Folders, CreateAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<FolderResponse>(StatusCodes.Status201Created).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPatch(ApiRoutes.FolderById, PatchAsync).RequireAuthorization(ApiPolicies.Write)
            .Accepts<FolderPatchRequest>("application/merge-patch+json", "application/json")
            .Produces<FolderResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete(ApiRoutes.FolderById, DeleteAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.FolderRestore, RestoreAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<FolderResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<IResult> ListAsync(
        ClaimsPrincipal user, IFolderUseCase useCase, CancellationToken cancellationToken, string? cursor = null, int? limit = null) =>
        TodoResponses.From(await useCase.ListAsync(user.ActorOf(), cursor, limit, cancellationToken));

    private static async Task<IResult> GetAsync(
        Guid id, ClaimsPrincipal user, IFolderUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.GetAsync(user.ActorOf(), id, cancellationToken));

    private static async Task<IResult> CreateAsync(
        CreateFolderRequest request, ClaimsPrincipal user, IFolderUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(
            await useCase.CreateAsync(user.ActorOf(), request, cancellationToken),
            folder => $"{ApiRoutes.Folders}/{folder.Id}");

    private static async Task<IResult> PatchAsync(
        Guid id, HttpRequest request, ClaimsPrincipal user, IFolderUseCase useCase, CancellationToken cancellationToken)
    {
        var (body, error) = await TodoResponses.ReadPatchAsync(request, cancellationToken);
        return error ?? TodoResponses.From(await useCase.PatchAsync(user.ActorOf(), id, body, cancellationToken));
    }

    private static async Task<IResult> DeleteAsync(
        Guid id, ClaimsPrincipal user, IFolderUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.DeleteAsync(user.ActorOf(), id, cancellationToken));

    private static async Task<IResult> RestoreAsync(
        Guid id, ClaimsPrincipal user, IFolderUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.RestoreAsync(user.ActorOf(), id, cancellationToken));
}
