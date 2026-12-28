using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Resources;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Ntfy;
using Microsoft.Extensions.Localization;

namespace Huskety.Server.Api.Endpoints;

/// <summary>ntfy-Anbindung des eigenen Kontos unter /api/v1/account/ntfy. Das Token wird nie ausgeliefert.</summary>
internal static class NtfyEndpoints
{
    public static IEndpointRouteBuilder MapNtfyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup(string.Empty).WithTags("Account");
        group.MapGet(ApiRoutes.AccountNtfy, GetAsync).RequireAuthorization(ApiPolicies.User)
            .Produces<NtfySettingsResponse>().ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPut(ApiRoutes.AccountNtfy, PutAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces<NtfySettingsResponse>().ProducesValidationProblem();
        group.MapDelete(ApiRoutes.AccountNtfy, DeleteAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces(StatusCodes.Status204NoContent).ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost(ApiRoutes.AccountNtfyTest, TestAsync).RequireAuthorization(ApiPolicies.Write)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        return endpoints;
    }

    private static async Task<IResult> GetAsync(ClaimsPrincipal user, INtfySettingsUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.GetAsync(user.ActorOf().UserId, cancellationToken));

    private static async Task<IResult> PutAsync(
        NtfySettingsRequest request, ClaimsPrincipal user, INtfySettingsUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.PutAsync(user.ActorOf().UserId, request, cancellationToken));

    private static async Task<IResult> DeleteAsync(ClaimsPrincipal user, INtfySettingsUseCase useCase, CancellationToken cancellationToken) =>
        TodoResponses.From(await useCase.DeleteAsync(user.ActorOf().UserId, cancellationToken));

    private static async Task<IResult> TestAsync(
        ClaimsPrincipal user, INtfySettingsUseCase useCase, IStringLocalizer<NtfyStrings> text, CancellationToken cancellationToken)
    {
        var message = new NtfyText(text["TestTitle"], text["TestMessage"]);
        return await useCase.TestAsync(user.ActorOf().UserId, message, cancellationToken) switch
        {
            NtfyTestOutcome.Sent => Results.NoContent(),
            NtfyTestOutcome.NotFound => ProblemResults.Create(
                StatusCodes.Status404NotFound, ProblemTypes.NotFound, "No ntfy settings are stored."),
            NtfyTestOutcome.NoServerUrl => Results.ValidationProblem(
                new Dictionary<string, string[]> { ["serverUrl"] = ["Required, this server has no default ntfy address."] },
                type: ProblemTypes.Validation),
            NtfyTestOutcome.Blocked => ProblemResults.Create(
                StatusCodes.Status422UnprocessableEntity, ProblemTypes.OutboundBlocked, "The ntfy address is not allowed."),
            NtfyTestOutcome.Unauthorized => ProblemResults.Create(
                StatusCodes.Status502BadGateway, ProblemTypes.NtfyUnauthorized, "The ntfy server rejected the token."),
            _ => ProblemResults.Create(
                StatusCodes.Status502BadGateway, ProblemTypes.NtfyUnreachable, "The ntfy server could not be reached."),
        };
    }
}
