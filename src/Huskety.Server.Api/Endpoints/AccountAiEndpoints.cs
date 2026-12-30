using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Ai;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Eigener KI-Zugang des Kontos unter /api/v1/account/ai (US-602a). Der Schluessel wird nie ausgeliefert.</summary>
internal static class AccountAiEndpoints
{
    public static IEndpointRouteBuilder MapAccountAiEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Account");
        group.MapGet(ApiRoutes.AccountAi, GetAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<AccountAiResponse>();
        group.MapPut(ApiRoutes.AccountAi, PutAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<AccountAiResponse>().ProducesValidationProblem().ProducesProblem(StatusCodes.Status403Forbidden);
        group.MapDelete(ApiRoutes.AccountAi, DeleteAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.AccountAiTest, TestAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        return endpoints;
    }

    private static async Task<IResult> GetAsync(ClaimsPrincipal user, IAccountAiUseCase useCase, CancellationToken cancellationToken) =>
        Results.Ok(await useCase.GetAsync(user.ActorOf().UserId, cancellationToken));

    private static async Task<IResult> PutAsync(
        AccountAiRequest request, ClaimsPrincipal user, IAccountAiUseCase useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.PutAsync(user.ActorOf().UserId, request, cancellationToken);
        return result.Saved is { } saved
            ? TodoResponses.From(saved)
            : ProblemResults.Create(
                StatusCodes.Status403Forbidden, ProblemTypes.OwnAiDisabled, "The administrator has disabled own AI providers.");
    }

    private static async Task<IResult> DeleteAsync(ClaimsPrincipal user, IAccountAiUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.DeleteAsync(user.ActorOf().UserId, cancellationToken));

    private static async Task<IResult> TestAsync(ClaimsPrincipal user, IAccountAiUseCase useCase, CancellationToken cancellationToken) =>
        await useCase.TestAsync(user.ActorOf().UserId, cancellationToken) switch
        {
            null => ProblemResults.Create(StatusCodes.Status404NotFound, ProblemTypes.NotFound, "No AI provider applies to this account."),
            AiCheckResult.Succeeded => Results.NoContent(),
            AiCheckResult.Blocked => ProblemResults.Create(
                StatusCodes.Status422UnprocessableEntity, ProblemTypes.OutboundBlocked, "The AI provider address is not allowed."),
            AiCheckResult.Unauthorized or AiCheckResult.KeyUnreadable => ProblemResults.Create(
                StatusCodes.Status502BadGateway, ProblemTypes.AiUnauthorized, "The AI provider rejected the key."),
            _ => ProblemResults.Create(
                StatusCodes.Status502BadGateway, ProblemTypes.AiUnreachable, "The AI provider could not be reached."),
        };
}
