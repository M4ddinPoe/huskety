using System.Text.Json;
using System.Text.Json.Nodes;

namespace Huskety.Poc.Handwriting;

/// <summary>
/// Macht aus der Modellantwort eine Liste von Zeilen. Erwartet {"lines": [...]},
/// toleriert aber Markdown-Codebloecke und faellt sonst auf "eine Zeile pro Textzeile" zurueck.
/// </summary>
internal static class RecognizedLinesParser
{
    public static IReadOnlyList<string> Parse(string content)
    {
        var text = StripCodeFence(content.Trim());
        var lines = TryReadJsonLines(text) ?? text.Split('\n');
        return lines
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();
    }

    private static IEnumerable<string>? TryReadJsonLines(string text)
    {
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(text);
        }
        catch (JsonException)
        {
            // Keine JSON-Antwort: der Aufrufer behandelt den Text als Klartext.
            return null;
        }

        return root is JsonObject obj && obj["lines"] is JsonArray array
            ? array.Select(item => item?.ToString() ?? string.Empty)
            : null;
    }

    private static string StripCodeFence(string text)
    {
        if (!text.StartsWith("```", StringComparison.Ordinal))
        {
            return text;
        }

        var firstLineEnd = text.IndexOf('\n', StringComparison.Ordinal);
        var closingFence = text.LastIndexOf("```", StringComparison.Ordinal);
        return firstLineEnd >= 0 && closingFence > firstLineEnd
            ? text[(firstLineEnd + 1)..closingFence].Trim()
            : text;
    }
}
