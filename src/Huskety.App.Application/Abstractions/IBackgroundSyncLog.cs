namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Protokoll des Abgleichs im Hintergrund (US-504), auf Android das Systemprotokoll. Die Meldungen enthalten nur Ablauf und Art
/// eines Fehlers, nie Inhalte, Adressen oder Tokens.
/// </summary>
public interface IBackgroundSyncLog
{
    void Info(string message);

    void Warn(string message);
}
