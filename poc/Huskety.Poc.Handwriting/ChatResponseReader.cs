using System.Text.Json.Nodes;

namespace Huskety.Poc.Handwriting;

/// <summary>
/// Liest choices[0].message.content aus der Antwort der Chat-Schnittstelle. Prueft die Struktur
/// vor jedem Zugriff, damit eine unerwartete Antwort nur dieses Foto scheitern laesst.
/// </summary>
internal static class ChatResponseReader
{
    private const string ExpectedPath = "choices[0].message.content";

    /// <exception cref="System.Text.Json.JsonException">Die Antwort ist kein JSON.</exception>
    /// <exception cref="InvalidDataException">Die Antwort hat nicht die erwartete Struktur.</exception>
    public static string ReadContent(string body)
    {
        if (JsonNode.Parse(body) is JsonObject root
            && root["choices"] is JsonArray { Count: > 0 } choices
            && choices[0] is JsonObject choice
            && choice["message"] is JsonObject message
            && message["content"] is JsonValue content
            && content.TryGetValue<string>(out var text))
        {
            return text;
        }

        throw new InvalidDataException($"Antwort enthaelt keine Nachricht ({ExpectedPath}).");
    }
}
