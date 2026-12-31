using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Contracts.Export;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Export;
using Huskety.Server.Application.Todos;
using Microsoft.Net.Http.Headers;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Export der eigenen Daten unter /api/v1/export als Datei <c>huskety-export-JJJJ-MM-TT.json</c>.</summary>
internal static class ExportEndpoints
{
    public static IEndpointRouteBuilder MapExportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(ApiRoutes.Export, GetAsync).RequireAuthorization(ApiPolicies.User).WithTags("Export")
            .Produces<HusketyExport>().ProducesProblem(StatusCodes.Status404NotFound);
        return endpoints;
    }

    private static async Task<IResult> GetAsync(
        HttpResponse response, ClaimsPrincipal user, IExportUseCase useCase, CancellationToken cancellationToken)
    {
        var result = await useCase.ExportAsync(user.ActorOf().UserId, cancellationToken);
        if (result is not { Outcome: TodoOutcome.Ok, Value: { } file })
        {
            return TodoResponses.From(result);
        }

        response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment") { FileName = file.FileName }.ToString();
        return TypedResults.Ok(file.Data);
    }
}
