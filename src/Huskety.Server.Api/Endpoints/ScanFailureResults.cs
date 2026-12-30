using Huskety.Contracts;
using Huskety.Server.Application.Scan;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Uebersetzt die Fehler eines Scans in Problem Details. Status und Typ der KI-Fehler wie bei <c>/account/ai/test</c>.</summary>
internal static class ScanFailureResults
{
    public static IResult From(ScanFailure failure) => failure switch
    {
        ScanFailure.ImageTooLarge => ProblemResults.Create(
            StatusCodes.Status413PayloadTooLarge, ProblemTypes.ImageTooLarge, "The image must not be larger than 5 MB."),
        ScanFailure.UnsupportedImage => ProblemResults.Create(
            StatusCodes.Status415UnsupportedMediaType, ProblemTypes.UnsupportedImage, "The image must be a JPEG or PNG."),
        ScanFailure.AiNotConfigured => ProblemResults.Create(
            StatusCodes.Status409Conflict, ProblemTypes.AiNotConfigured, "No AI provider is set up for this account."),
        ScanFailure.LimitReached => ProblemResults.Create(
            StatusCodes.Status429TooManyRequests, ProblemTypes.ScanLimit, "Too many scans in the last hour, try again later."),
        ScanFailure.OutboundBlocked => ProblemResults.Create(
            StatusCodes.Status422UnprocessableEntity, ProblemTypes.OutboundBlocked, "The AI provider address is not allowed."),
        ScanFailure.AiUnauthorized => ProblemResults.Create(
            StatusCodes.Status502BadGateway, ProblemTypes.AiUnauthorized, "The AI provider rejected the key."),
        _ => ProblemResults.Create(
            StatusCodes.Status502BadGateway, ProblemTypes.AiUnreachable, "The AI provider could not be reached."),
    };
}
