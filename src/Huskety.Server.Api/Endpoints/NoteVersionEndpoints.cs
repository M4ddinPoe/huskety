using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Aufgehobene Fassungen der Notiz einer Aufgabe unter /api/v1/tasks/{id}/note-versions.</summary>
internal static class NoteVersionEndpoints
{
    public static IEndpointRouteBuilder MapNoteVersionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Tasks");
        group.MapGet(ApiRoutes.TaskNoteVersions, ListAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<IReadOnlyList<NoteVersionResponse>>().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.TaskNoteVersionRestore, RestoreAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<TaskResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<IResult> ListAsync(
        Guid id, ClaimsPrincipal user, INoteVersionUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.ListAsync(user.ActorOf(), id, cancellationToken));

    private static async Task<IResult> RestoreAsync(
        Guid id, Guid versionId, ClaimsPrincipal user, INoteVersionUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.RestoreAsync(user.ActorOf(), id, versionId, cancellationToken));
}
