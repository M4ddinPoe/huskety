using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Huskety.Server.Application.Ai;

namespace Huskety.Server.Infrastructure.Ai;

/// <summary>
/// Rumpf und Antwort einer OpenAI-kompatiblen Chat Completion mit Bild. Ohne <c>response_format</c>, weil nicht jeder
/// Anbieter es kennt; dass nur JSON kommt, verlangt der Prompt.
/// </summary>
internal static class AiChatMessages
{
    /// <summary>Haengt <c>/chat/completions</c> an den Pfad der Basis-URL an, egal ob sie mit <c>/</c> endet.</summary>
    public static Uri CompletionsUrl(Uri baseUrl) =>
        new UriBuilder(baseUrl) { Path = baseUrl.AbsolutePath.TrimEnd('/') + "/chat/completions" }.Uri;

    public static HttpContent Body(string model, AiImagePrompt prompt)
    {
        var imageUrl = $"data:{prompt.MediaType};base64,{Convert.ToBase64String(prompt.Image.Span)}";
        var body = new JsonObject
        {
            ["model"] = model,
            ["messages"] = new JsonArray(new JsonObject
            {
                ["role"] = "user",
                ["content"] = new JsonArray(
                    new JsonObject { ["type"] = "text", ["text"] = prompt.Text },
                    new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = imageUrl } }),
            }),
        };
        return new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
    }

    /// <summary>
    /// Der Text aus <c>choices[0].message.content</c>, als Zeichenkette oder als Liste von Textteilen. <c>null</c>, wenn die
    /// Antwort nicht dem Format entspricht.
    /// </summary>
    public static async Task<string?> ContentAsync(HttpContent content, CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            return MessageContent(document.RootElement) is { } message ? TextOf(message) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static JsonElement? MessageContent(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("choices", out var choices)
            || choices.ValueKind != JsonValueKind.Array
            || choices.GetArrayLength() == 0)
        {
            return null;
        }

        var first = choices[0];
        return first.ValueKind == JsonValueKind.Object
            && first.TryGetProperty("message", out var message)
            && message.ValueKind == JsonValueKind.Object
            && message.TryGetProperty("content", out var text)
                ? text
                : null;
    }

    private static string? TextOf(JsonElement content) => content.ValueKind switch
    {
        JsonValueKind.String => content.GetString(),
        JsonValueKind.Null => string.Empty,
        JsonValueKind.Array => string.Concat(content.EnumerateArray()
            .Where(part => part.ValueKind == JsonValueKind.Object
                && part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
            .Select(part => part.GetProperty("text").GetString())),
        _ => null,
    };
}
