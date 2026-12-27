namespace Huskety.App.Application.Sync;

/// <summary>
/// Gleicht lokale Aenderungen mit dem Server ab: erst senden, dann abholen. Ohne Konto geschieht nichts.
/// Die Oberflaeche wartet nie darauf, die Aenderungen sind schon vorher lokal gespeichert.
/// </summary>
public interface ISyncService
{
    SyncStatus Status { get; }

    /// <summary>Wird ausgeloest, wenn sich <see cref="Status"/> aendert.</summary>
    event EventHandler? StatusChanged;

    /// <summary>Wird ausgeloest, wenn der Server Aenderungen abgelehnt hat. Sie wurden auf den Serverstand zurueckgesetzt.</summary>
    event EventHandler<IReadOnlyList<SyncRejection>>? Rejected;

    /// <summary>Gleicht jetzt ab. Laeuft schon ein Abgleich, kehrt der Aufruf sofort zurueck.</summary>
    Task SyncNowAsync(CancellationToken cancellationToken);

    /// <summary>Aktualisiert den Stand aus der lokalen Warteschlange, ohne den Server zu fragen.</summary>
    Task RefreshStatusAsync(CancellationToken cancellationToken);
}
