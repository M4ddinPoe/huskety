using System.Text.Json;
using System.Text.Json.Serialization;
using Huskety.Contracts.Export;

namespace Huskety.App.Application.Import;

/// <summary>
/// Liest eine Exportdatei im lokalen Modus so streng wie der Server (US-702a): hoechstens 20 MB, zuerst <c>format</c> und
/// <c>formatVersion</c>, dann der Rest ueber die DTOs. Pflichtfelder muessen vorhanden sein, nicht leerbare Felder duerfen nicht
/// <c>null</c> sein, unbekannte Felder sind ein Fehler. Inhalte der Datei werden weder gemerkt noch geloggt.
/// </summary>
internal static class LocalImportReader
{
    private static readonly JsonSerializerOptions _options = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Die Datei, oder <c>null</c> mit dem Grund, warum sie nicht lesbar ist.</summary>
    public static (HusketyExport? File, ImportStatus Status) Read(ReadOnlyMemory<byte> file)
    {
        if (file.Length > ExportFormat.MaxImportBytes)
        {
            return (null, ImportStatus.TooLarge);
        }

        try
        {
            using var document = JsonDocument.Parse(file);
            return Read(document.RootElement);
        }
        catch (JsonException)
        {
            return (null, ImportStatus.Invalid);
        }
    }

    private static (HusketyExport? File, ImportStatus Status) Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("format", out var format)
            || format.ValueKind != JsonValueKind.String
            || format.GetString() != ExportFormat.Name
            || !root.TryGetProperty("formatVersion", out var version)
            || version.ValueKind != JsonValueKind.Number)
        {
            return (null, ImportStatus.Invalid);
        }

        if (!version.TryGetInt32(out var number) || number != ExportFormat.Version)
        {
            return (null, ImportStatus.UnsupportedVersion);
        }

        // Eine JsonException hier faengt der Aufrufer: fehlende, unbekannte oder falsch getypte Felder.
        return root.Deserialize<HusketyExport>(_options) is { } export ? (export, ImportStatus.Ok) : (null, ImportStatus.Invalid);
    }
}
