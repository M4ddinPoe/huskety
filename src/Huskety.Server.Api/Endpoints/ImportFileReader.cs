using System.Text.Json;
using System.Text.Json.Serialization;
using Huskety.Contracts;
using Huskety.Contracts.Export;
using Microsoft.Net.Http.Headers;

namespace Huskety.Server.Api.Endpoints;

/// <summary>
/// Liest eine Exportdatei aus dem Rumpf (<c>application/json</c>, hoechstens <see cref="ExportFormat.MaxImportBytes"/>).
/// Zuerst <c>format</c> und <c>formatVersion</c>, dann der Rest ueber die DTOs: Pflichtfelder muessen vorhanden sein, nicht leerbare
/// Felder duerfen nicht <c>null</c> sein, unbekannte Felder sind ein Fehler. Gelesen wird hoechstens ein Byte ueber der Grenze.
/// </summary>
internal static class ImportFileReader
{
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static async Task<(HusketyExport? File, IResult? Error)> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (!IsPlainJson(request))
        {
            return (null, ProblemResults.Create(
                StatusCodes.Status415UnsupportedMediaType, ProblemTypes.ImportInvalid, "The content type must be application/json."));
        }

        if (request.ContentLength > ExportFormat.MaxImportBytes
            || await ReadCappedAsync(request.Body, cancellationToken) is not { } body)
        {
            return (null, ProblemResults.Create(
                StatusCodes.Status413PayloadTooLarge, ProblemTypes.ImportTooLarge, "The file must not be larger than 20 MB."));
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            return Read(document.RootElement);
        }
        catch (JsonException)
        {
            return (null, Invalid("body", "Must be valid JSON."));
        }
    }

    private static bool IsPlainJson(HttpRequest request) =>
        MediaTypeHeaderValue.TryParse(request.ContentType, out var type)
        && string.Equals(type.MediaType.Value, "application/json", StringComparison.OrdinalIgnoreCase);

    private static (HusketyExport? File, IResult? Error) Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("format", out var format)
            || format.ValueKind != JsonValueKind.String
            || format.GetString() != ExportFormat.Name)
        {
            return (null, Invalid("format", $"Must be {ExportFormat.Name}."));
        }

        if (!root.TryGetProperty("formatVersion", out var version) || version.ValueKind != JsonValueKind.Number)
        {
            return (null, Invalid("formatVersion", "Must be a number."));
        }

        if (!version.TryGetInt32(out var number) || number != ExportFormat.Version)
        {
            return (null, ProblemResults.Create(
                StatusCodes.Status422UnprocessableEntity, ProblemTypes.ImportVersion, $"Only format version {ExportFormat.Version} is supported."));
        }

        try
        {
            return (root.Deserialize<HusketyExport>(_options), null);
        }
        catch (JsonException exception)
        {
            // Nur der Pfad, nie der Wert: die Meldung darf keine Inhalte der Datei wiedergeben.
            return (null, Invalid(exception.Path ?? "body", "Is missing, null where not allowed, unknown or of the wrong type."));
        }
    }

    public static IResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        Results.ValidationProblem(
            errors.ToDictionary(pair => pair.Key, pair => pair.Value),
            title: "The file is not a valid export.",
            type: ProblemTypes.ImportInvalid);

    private static IResult Invalid(string field, string message) =>
        Invalid(new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>Der Rumpf, oder <c>null</c>, wenn er groesser als die Grenze ist.</summary>
    private static async Task<byte[]?> ReadCappedAsync(Stream body, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            if (buffer.Length + read > ExportFormat.MaxImportBytes)
            {
                return null;
            }

            buffer.Write(chunk, 0, read);
        }

        return buffer.ToArray();
    }
}
