using System.Text.Json;
using Huskety.Contracts;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Api.Endpoints;

/// <summary>Uebersetzt Ergebnisse der Use Cases in HTTP-Antworten. Fremde und fehlende Eintraege sehen gleich aus (404).</summary>
internal static class TodoResponses
{
    public static IResult From<T>(TodoResult<T> result, Func<T, string>? location = null) => result.Outcome switch
    {
        TodoOutcome.Ok => Results.Ok(result.Value),
        TodoOutcome.Created => Results.Created(location?.Invoke(result.Value!), result.Value),
        TodoOutcome.NotFound => NotFound(),
        TodoOutcome.Conflict => ProblemResults.Create(
            StatusCodes.Status409Conflict, ProblemTypes.AlreadyExists, "An entry with this id already exists."),
        _ => Results.ValidationProblem(
            result.Errors!.ToDictionary(pair => pair.Key, pair => pair.Value),
            title: "One or more fields are not valid.",
            type: ProblemTypes.Validation),
    };

    public static IResult From(TodoOutcome outcome) => outcome == TodoOutcome.Ok ? Results.NoContent() : NotFound();

    /// <summary>Liest den Rumpf eines JSON Merge Patch (<c>application/merge-patch+json</c> oder <c>application/json</c>).</summary>
    public static async Task<(JsonElement Body, IResult? Error)> ReadPatchAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (!request.HasJsonContentType())
        {
            return (default, ProblemResults.Create(
                StatusCodes.Status415UnsupportedMediaType, ProblemTypes.Validation, "The content type must be application/merge-patch+json or application/json."));
        }

        try
        {
            using var document = await JsonDocument.ParseAsync(request.Body, cancellationToken: cancellationToken);
            return (document.RootElement.Clone(), null);
        }
        catch (JsonException)
        {
            var errors = new Dictionary<string, string[]> { ["body"] = ["Must be valid JSON."] };
            return (default, Results.ValidationProblem(errors, title: "The body is not valid.", type: ProblemTypes.Validation));
        }
    }

    private static IResult NotFound() =>
        ProblemResults.Create(StatusCodes.Status404NotFound, ProblemTypes.NotFound, "The entry does not exist.");
}
