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

    /// <summary>
    /// Wird ausgeloest, wenn Aenderungen mit endgueltigem Grund automatisch verworfen und auf den Serverstand gesetzt wurden.
    /// Alle anderen abgelehnten Aenderungen bleiben in der Liste <see cref="GetUnsyncedAsync"/>.
    /// </summary>
    event EventHandler<IReadOnlyList<SyncRejection>>? Discarded;

    /// <summary>
    /// Wird ausgeloest, wenn ein Abgleich Aenderungen von anderen Geraeten lokal uebernommen hat (US-408) oder die lokalen Daten
    /// ersetzt bzw. beim Abmelden geloescht wurden (US-409, US-410); die Oberflaeche laedt dann neu. Kann auf einem
    /// Hintergrund-Thread kommen.
    /// </summary>
    event EventHandler? RemoteChangesApplied;

    /// <summary>
    /// Gleicht jetzt ab. Laeuft schon ein Abgleich, kehrt der Aufruf sofort zurueck; der laufende Abgleich gleicht danach
    /// ein weiteres Mal ab, damit nichts verloren geht, was waehrenddessen angefragt wurde.
    /// </summary>
    Task SyncNowAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Gleicht ab wie <see cref="SyncNowAsync"/> und mit derselben Sperre, wartet aber einen laufenden Abgleich ab, statt sofort
    /// zurueckzukehren; danach gleicht er selbst ab. Kehrt erst zurueck, wenn dieser Abgleich fertig ist (US-504, Hintergrund).
    /// </summary>
    Task SyncAndWaitAsync(CancellationToken cancellationToken);

    /// <summary>Die Liste "Nicht abgeglichen": abgelehnte Aenderungen, ueber die der Nutzer entscheidet.</summary>
    Task<IReadOnlyList<SyncRejection>> GetUnsyncedAsync(CancellationToken cancellationToken);

    /// <summary>Sendet die abgelehnte Aenderung mit dem aktuellen lokalen Wert erneut und gleicht ab.</summary>
    Task RetryAsync(SyncRejection rejection, CancellationToken cancellationToken);

    /// <summary>Verwirft die abgelehnte Aenderung bewusst: Die App holt den Serverstand des Feldes (auch spaeter, wenn es jetzt nicht geht).</summary>
    Task DiscardAsync(SyncRejection rejection, CancellationToken cancellationToken);

    /// <summary>
    /// US-409: Uebernimmt die lokalen Eintraege in das Konto (mit ihren IDs, gleichnamige Listen bleiben getrennt, der Eingang
    /// wird zusammengelegt) und gleicht ab. Ohne Konto geschieht nichts.
    /// </summary>
    Task AdoptLocalAsync(CancellationToken cancellationToken);

    /// <summary>US-409: Verwirft die lokalen Eintraege (die Oberflaeche hat vorher nachgefragt) und holt den Stand des Kontos.</summary>
    Task DiscardLocalAsync(CancellationToken cancellationToken);

    /// <summary>Aktualisiert den Stand aus der lokalen Warteschlange, ohne den Server zu fragen.</summary>
    Task RefreshStatusAsync(CancellationToken cancellationToken);
}
