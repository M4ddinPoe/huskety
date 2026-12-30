namespace Huskety.Server.Application.Ai;

/// <summary>
/// Der fuer ein Konto zu nutzende KI-Anbieter mit entschluesseltem Schluessel. Bewusst kein Record, damit der Schluessel
/// nie ueber <see cref="object.ToString"/> in Logs oder Fehlermeldungen landet.
/// </summary>
public sealed class AiProvider(Uri baseUrl, string model, string? apiKey)
{
    public Uri BaseUrl { get; } = baseUrl;

    public string Model { get; } = model;

    /// <summary>Leer, wenn der Anbieter keinen Schluessel braucht.</summary>
    public string? ApiKey { get; } = apiKey;
}
