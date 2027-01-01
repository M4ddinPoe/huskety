using System.Text.Json;
using Huskety.Contracts.Export;

namespace Huskety.App.Application.Import;

/// <summary>
/// Grobe Pruefung einer Importdatei vor der Nachfrage: Groesse, <c>format</c>, <c>formatVersion</c> und die Felder
/// <c>lists</c> und <c>tasks</c>. Alles Weitere prueft beim Import der Server bzw. im lokalen Modus <see cref="LocalImportValidator"/>;
/// hier wird nur gezaehlt, nichts gemerkt.
/// </summary>
internal static class ImportFilePreview
{
    public static ImportPreview Read(ReadOnlyMemory<byte> file)
    {
        if (file.Length > ExportFormat.MaxImportBytes)
        {
            return ImportPreview.Failure(ImportStatus.TooLarge);
        }

        try
        {
            using var document = JsonDocument.Parse(file);
            return Read(document.RootElement);
        }
        catch (JsonException)
        {
            return ImportPreview.Failure(ImportStatus.Invalid);
        }
    }

    private static ImportPreview Read(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("format", out var format)
            || format.ValueKind != JsonValueKind.String
            || format.GetString() != ExportFormat.Name
            || !root.TryGetProperty("formatVersion", out var version)
            || version.ValueKind != JsonValueKind.Number)
        {
            return ImportPreview.Failure(ImportStatus.Invalid);
        }

        if (!version.TryGetInt32(out var number) || number != ExportFormat.Version)
        {
            return ImportPreview.Failure(ImportStatus.UnsupportedVersion);
        }

        if (!root.TryGetProperty("lists", out var lists) || lists.ValueKind != JsonValueKind.Array
            || !root.TryGetProperty("tasks", out var tasks) || tasks.ValueKind != JsonValueKind.Array)
        {
            return ImportPreview.Failure(ImportStatus.Invalid);
        }

        // Der Eingang wird nicht angelegt und zaehlt wie in der Antwort des Servers nicht mit.
        var listCount = lists.EnumerateArray().Count(list => !IsInbox(list));
        return new ImportPreview(ImportStatus.Ok, listCount, tasks.GetArrayLength());
    }

    private static bool IsInbox(JsonElement list) =>
        list.ValueKind == JsonValueKind.Object
        && list.TryGetProperty("isInbox", out var inbox)
        && inbox.ValueKind == JsonValueKind.True;
}
