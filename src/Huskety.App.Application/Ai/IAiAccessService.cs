namespace Huskety.App.Application.Ai;

/// <summary>
/// Eigener KI-Zugang des Kontos (US-602b). Er liegt nur auf dem Server, der Schluessel verschluesselt; ohne Verbindung ist der
/// Bereich nicht nutzbar. Fehler kommen als <see cref="AiStatus"/>, nie als Ausnahme.
/// </summary>
public interface IAiAccessService
{
    Task<AiResult> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Prueft die Eingaben wie der Server und speichert sie als eigenen Zugang.</summary>
    Task<AiResult> SaveAsync(AiInput input, CancellationToken cancellationToken);

    /// <summary>
    /// Speichert die Eingaben (sofern welche da sind) und laesst den Server danach den geltenden Zugang beim Anbieter pruefen.
    /// </summary>
    Task<AiResult> TestAsync(AiInput input, CancellationToken cancellationToken);

    /// <summary>Entfernt den eigenen Zugang samt Schluessel; danach gilt der Zugang des Admins oder keiner.</summary>
    Task<AiResult> DeleteAsync(CancellationToken cancellationToken);
}
