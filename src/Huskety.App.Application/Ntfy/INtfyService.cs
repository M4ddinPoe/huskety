namespace Huskety.App.Application.Ntfy;

/// <summary>
/// ntfy-Anbindung des Kontos (US-503c). Sie liegt nur auf dem Server, das Token verschluesselt; ohne Verbindung ist der Bereich
/// nicht nutzbar. Fehler kommen als <see cref="NtfyStatus"/>, nie als Ausnahme.
/// </summary>
public interface INtfyService
{
    Task<NtfyResult> LoadAsync(CancellationToken cancellationToken);

    /// <summary>Prueft die Eingaben wie der Server und speichert sie.</summary>
    Task<NtfyResult> SaveAsync(NtfyInput input, CancellationToken cancellationToken);

    /// <summary>Speichert die Eingaben und laesst den Server danach eine Testnachricht senden.</summary>
    Task<NtfyResult> TestAsync(NtfyInput input, CancellationToken cancellationToken);

    /// <summary>Entfernt die Anbindung samt Token; danach sendet der Server keine Erinnerungen mehr per ntfy.</summary>
    Task<NtfyStatus> DeleteAsync(CancellationToken cancellationToken);
}
