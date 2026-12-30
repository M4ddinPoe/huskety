using Huskety.Server.Application.Ai;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Spricht mit einem OpenAI-kompatiblen KI-Anbieter, immer ueber den HttpClient <c>outbound</c>.</summary>
public interface IAiClient
{
    /// <summary>Ruft <c>GET {baseUrl}/models</c> auf und meldet, ob der Anbieter erreichbar ist und den Schluessel annimmt.</summary>
    Task<AiCheckResult> ListModelsAsync(Uri baseUrl, string? apiKey, CancellationToken cancellationToken);

    /// <summary>
    /// Ruft <c>POST {baseUrl}/chat/completions</c> mit dem Prompt und dem Bild als <c>data:</c>-URL auf und liefert den
    /// Text der Antwort. Bild und Antwort bleiben im Speicher und werden nie geloggt.
    /// </summary>
    Task<AiChatResult> CompleteWithImageAsync(AiImagePrompt prompt, AiProvider provider, CancellationToken cancellationToken);
}
