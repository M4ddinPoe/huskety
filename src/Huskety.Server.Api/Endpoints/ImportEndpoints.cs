using System.Diagnostics;
using System.Security.Claims;
using Huskety.Contracts;
using Huskety.Contracts.Export;
using Huskety.Server.Api.Security;
using Huskety.Server.Application.Import;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// POST /api/v1/import: spielt eine Exportdatei in das eigene Konto ein, ohne Vorhandenes zu ueberschreiben (Policy <c>write</c>).
/// Geloggt werden nur Zahlen und Dauer, nie Inhalte der Datei.
/// </summary>
internal static partial class ImportEndpoints
{
    private const string _logCategory = "Huskety.Server.Api.Endpoints.ImportEndpoints";

    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost(ApiRoutes.Import, ImportAsync).RequireAuthorization(ApiPolicies.Write).WithTags("Export")
            .Accepts<HusketyExport>("application/json")
            .Produces<ImportResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .ProducesProblem(StatusCodes.Status415UnsupportedMediaType)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        return endpoints;
    }

    private static async Task<IResult> ImportAsync(
        HttpRequest request, ClaimsPrincipal user, IImportUseCase useCase, ILoggerFactory loggers, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        var (file, error) = await ImportFileReader.ReadAsync(request, cancellationToken);
        if (file is null)
        {
            return error!;
        }

        var result = await useCase.ImportAsync(user.ActorOf(), file, cancellationToken);
        if (result is not { Outcome: TodoOutcome.Ok, Value: { } counts })
        {
            return result.Outcome == TodoOutcome.Invalid ? ImportFileReader.Invalid(result.Errors!) : TodoResponses.From(result);
        }

        Log(loggers.CreateLogger(_logCategory), counts, started);
        return Results.Ok(counts);
    }

    private static void Log(ILogger logger, ImportResponse counts, long started)
    {
        var durationMs = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        var skipped = counts.Folders.Skipped + counts.Lists.Skipped + counts.Tasks.Skipped;
        LogImported(logger, counts.Folders.Imported, counts.Lists.Imported, counts.Tasks.Imported, skipped, durationMs);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Import: {Folders} Ordner, {Lists} Listen, {Tasks} Aufgaben angelegt, {Skipped} uebersprungen, {DurationMs} ms")]
    private static partial void LogImported(ILogger logger, int folders, int lists, int tasks, int skipped, long durationMs);
}
