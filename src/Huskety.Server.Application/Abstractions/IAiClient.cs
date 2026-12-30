using Huskety.Server.Application.Ai;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Spricht mit einem OpenAI-kompatiblen KI-Anbieter, immer ueber den HttpClient <c>outbound</c>.</summary>
public interface IAiClient
{
    /// <summary>Ruft <c>GET {baseUrl}/models</c> auf und meldet, ob der Anbieter erreichbar ist und den Schluessel annimmt.</summary>
    Task<AiCheckResult> ListModelsAsync(Uri baseUrl, string? apiKey, CancellationToken cancellationToken);
}
