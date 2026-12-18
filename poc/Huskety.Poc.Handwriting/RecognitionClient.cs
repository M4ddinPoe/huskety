using System.Text;
using System.Text.Json.Nodes;

namespace Huskety.Poc.Handwriting;

/// <summary>Schickt ein Foto an eine OpenAI-kompatible Chat-Schnittstelle (/chat/completions).</summary>
internal sealed class RecognitionClient(HttpClient http, PocSettings settings)
{
    private const int MaxErrorLength = 500;

    public async Task<string> RecognizeAsync(Photo photo, CancellationToken cancellationToken)
    {
        var dataUrl = await photo.ToDataUrlAsync(cancellationToken);
        using var content = new StringContent(CreatePayload(dataUrl).ToJsonString(), Encoding.UTF8, "application/json");
        using var response = await http.PostAsync(new Uri(settings.Endpoint, "chat/completions"), content, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var shortBody = body.Length > MaxErrorLength ? body[..MaxErrorLength] + " ..." : body;
            throw new HttpRequestException($"HTTP {(int)response.StatusCode}: {shortBody}");
        }

        return JsonNode.Parse(body)?["choices"]?[0]?["message"]?["content"]?.ToString()
            ?? throw new HttpRequestException("Antwort enthaelt keine Nachricht (choices[0].message.content).");
    }

    private JsonObject CreatePayload(string dataUrl)
    {
        var message = new JsonObject
        {
            ["role"] = "user",
            ["content"] = new JsonArray(
                new JsonObject { ["type"] = "text", ["text"] = settings.Prompt },
                new JsonObject { ["type"] = "image_url", ["image_url"] = new JsonObject { ["url"] = dataUrl } }),
        };

        var payload = new JsonObject
        {
            ["model"] = settings.Model,
            ["temperature"] = 0,
            ["messages"] = new JsonArray(message),
        };

        if (settings.JsonMode)
        {
            payload["response_format"] = new JsonObject { ["type"] = "json_object" };
        }

        return payload;
    }
}
