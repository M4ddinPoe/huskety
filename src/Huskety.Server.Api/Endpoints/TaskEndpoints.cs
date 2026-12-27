using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Aufgaben unter /api/v1/tasks, filterbar mit <c>?list=…&amp;due=today</c>.</summary>
internal static class TaskEndpoints
{
    public static IEndpointRouteBuilder MapTaskEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Tasks");
        group.MapGet(ApiRoutes.Tasks, ListAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<Page<TaskResponse>>().ProducesValidationProblem();
        group.MapGet(ApiRoutes.TaskById, GetAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<TaskResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.Tasks, CreateAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<TaskResponse>(StatusCodes.Status201Created).ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPatch(ApiRoutes.TaskById, PatchAsync).RequireAuthorization(ApiPolicies.Write)
            .Accepts<TaskPatchRequest>("application/merge-patch+json", "application/json")
            .Produces<TaskResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete(ApiRoutes.TaskById, DeleteAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.TaskRestore, RestoreAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<TaskResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<IResult> ListAsync(
        ClaimsPrincipal user,
        ITaskUseCase useCase,
        CancellationToken cancellationToken,
        string? list = null,
        string? due = null,
        string? cursor = null,
        int? limit = null) =>
        TodoResponses.From(await useCase.ListAsync(user.ActorOf(), new TaskQuery(list, due, cursor, limit), cancellationToken));

    private static async Task<IResult> GetAsync(
        Guid id, ClaimsPrincipal user, ITaskUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.GetAsync(user.ActorOf(), id, cancellationToken));

    private static async Task<IResult> CreateAsync(
        CreateTaskRequest request, ClaimsPrincipal user, ITaskUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(
            await useCase.CreateAsync(user.ActorOf(), request, cancellationToken),
            task => $"{ApiRoutes.Tasks}/{task.Id}");

    private static async Task<IResult> PatchAsync(
        Guid id, HttpRequest request, ClaimsPrincipal user, ITaskUseCase useCase, CancellationToken cancellationToken)
    {
        var (body, error) = await TodoResponses.ReadPatchAsync(request, cancellationToken);
        return error ?? TodoResponses.From(await useCase.PatchAsync(user.ActorOf(), id, body, cancellationToken));
    }

    private static async Task<IResult> DeleteAsync(
        Guid id, ClaimsPrincipal user, ITaskUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.DeleteAsync(user.ActorOf(), id, cancellationToken));

    private static async Task<IResult> RestoreAsync(
        Guid id, ClaimsPrincipal user, ITaskUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.RestoreAsync(user.ActorOf(), id, cancellationToken));
}
