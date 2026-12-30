using System.Globalization;
using System.Text.Json;
using Huskety.Contracts;

namespace Huskety.Server.Application.Scan;

/// <summary>
/// Liest die Antwort der KI. Erwartet wird <c>{ "items": [ { "title": "…", "dueDate": "YYYY-MM-DD" } ] }</c>, ein Codeblock
/// darum herum wird entfernt. Ist die Antwort kein solches JSON, wird jede nicht leere Zeile ein Titel. Hoechstens
/// <see cref="MaxItems"/> Vorschlaege, Titel auf <see cref="MaxTitleLength"/> Zeichen gekuerzt, ungueltige Daten fallen weg.
/// </summary>
public static class ScanAnswerParser
{
    public const int MaxItems = 50;

    public const int MaxTitleLength = 200;

    private const string _fence = "```";

    public static IReadOnlyList<ScanItem> Parse(string? answer)
    {
        var text = WithoutFence(answer ?? string.Empty);
        var parsed = TryParseJson(text) ?? FromLines(text);
        return parsed.Take(MaxItems).ToList();
    }

    private static string WithoutFence(string answer)
    {
        var text = answer.Trim();
        if (!text.StartsWith(_fence, StringComparison.Ordinal))
        {
            return text;
        }

        var firstLineEnd = text.IndexOf('\n', StringComparison.Ordinal);
        text = firstLineEnd < 0 ? string.Empty : text[(firstLineEnd + 1)..];
        return text.EndsWith(_fence, StringComparison.Ordinal) ? text[..^_fence.Length].Trim() : text.Trim();
    }

    private static List<ScanItem>? TryParseJson(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            return ItemsOf(document.RootElement) is { } items ? FromJson(items) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static JsonElement? ItemsOf(JsonElement root)
    {
        if (root.ValueKind == JsonValueKind.Array)
        {
            return root;
        }

        return root.ValueKind == JsonValueKind.Object
            && root.TryGetProperty("items", out var items)
            && items.ValueKind == JsonValueKind.Array
                ? items
                : null;
    }

    private static List<ScanItem> FromJson(JsonElement items)
    {
        var result = new List<ScanItem>();
        foreach (var element in items.EnumerateArray())
        {
            var (title, dueDate) = element.ValueKind switch
            {
                JsonValueKind.Object => (StringOf(element, "title"), DateOf(StringOf(element, "dueDate"))),
                JsonValueKind.String => (element.GetString(), null),
                _ => (null, null),
            };
            if (Title(title) is { } shortened)
            {
                result.Add(new ScanItem(shortened, dueDate));
            }
        }

        return result;
    }

    private static List<ScanItem> FromLines(string text) =>
        text.Split('\n')
            .Select(Title)
            .OfType<string>()
            .Select(title => new ScanItem(title, null))
            .ToList();

    private static string? StringOf(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string? DateOf(string? value) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : null;

    /// <summary>Gekuerzter Titel ohne Leerraum am Rand, <c>null</c> wenn nichts bleibt. Ein Ersatzzeichenpaar wird nie getrennt.</summary>
    private static string? Title(string? value)
    {
        var title = value?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            return null;
        }

        if (title.Length <= MaxTitleLength)
        {
            return title;
        }

        var length = char.IsHighSurrogate(title[MaxTitleLength - 1]) ? MaxTitleLength - 1 : MaxTitleLength;
        return title[..length].TrimEnd();
    }
}
