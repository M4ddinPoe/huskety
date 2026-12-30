using System.Globalization;
using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Scan;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// POST /api/v1/scan (US-603a): Foto eines Zettels als <c>multipart/form-data</c> mit dem Feld <c>image</c>, Antwort sind
/// Aufgabenvorschlaege. Gespeichert wird nichts. Weil der Scan den KI-Zugang verbraucht, braucht er die Policy <c>write</c>.
/// </summary>
internal static class ScanEndpoints
{
    public static IEndpointRouteBuilder MapScanEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(ApiRoutes.Scan, ScanAsync).RequireAuthorization(ApiPolicies.Write).WithTags("Scan")
            .Accepts<ScanForm>("multipart/form-data")
            .Produces<ScanResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway);
        return endpoints;
    }

    private static async Task<IResult> ScanAsync(
        HttpRequest request, ClaimsPrincipal user, IScanUseCase useCase, CancellationToken cancellationToken)
    {
        var (image, error) = await ScanImageReader.ReadAsync(request, cancellationToken);
        if (image is null)
        {
            return ReadFailure(error);
        }

        var result = await useCase.ScanAsync(user.ActorOf().UserId, image, cancellationToken);
        if (result.RetryAfter is { } retryAfter)
        {
            request.HttpContext.Response.Headers.RetryAfter =
                Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        return result.Response is { } response ? Results.Ok(response) : ScanFailureResults.From(result.Failure);
    }

    private static IResult ReadFailure(ScanImageError error) => error switch
    {
        ScanImageError.TooLarge => ScanFailureResults.From(ScanFailure.ImageTooLarge),
        _ => Results.ValidationProblem(
            new Dictionary<string, string[]> { [ScanImageReader.FieldName] = ["Send the image as multipart/form-data in the field 'image'."] },
            title: "The image is missing.",
            type: ProblemTypes.Validation),
    };
}
