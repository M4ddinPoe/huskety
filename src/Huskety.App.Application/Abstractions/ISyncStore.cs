using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Application.Abstractions;

/// <summary>
/// Lokaler Teil des Abgleichs: die Warteschlange ausstehender Aenderungen und der Abgleichszustand je Konto.
/// Die Warteschlange wird in derselben SQLite-Transaktion geschrieben wie die Datenaenderung selbst.
/// </summary>
public interface ISyncStore
{
    /// <summary>Anzahl der noch nicht bestaetigten Aenderungen.</summary>
    Task<int> CountPendingAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Liefert bis zu <paramref name="max"/> Aenderungen in der Reihenfolge Ordner, Listen, Aufgaben (Verweise zuerst).
    /// Jede Aenderung bekommt ihre <c>ChangeId</c> einmal und behaelt sie bis zur Bestaetigung, auch ueber einen Abbruch hinweg;
    /// eine erneute Sendung traegt dieselbe ID und wird vom Server ignoriert.
    /// </summary>
    Task<IReadOnlyList<SyncChange>> PrepareBatchAsync(int max, CancellationToken cancellationToken);

    /// <summary>
    /// Nimmt bestaetigte und abgelehnte Aenderungen aus der Warteschlange. Wurde ein Feld inzwischen erneut geaendert,
    /// bleibt es vorgemerkt. Gibt die abgelehnten Aenderungen zurueck.
    /// </summary>
    Task<IReadOnlyList<SyncRejection>> AcknowledgeAsync(IReadOnlyList<ChangeResult> results, CancellationToken cancellationToken);

    /// <summary>Der gemerkte Cursor des Kontos (0 am Anfang) und der Zeitpunkt des letzten Abgleichs.</summary>
    Task<(long Cursor, DateTimeOffset? LastSyncAt)> GetCheckpointAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// Speichert abgeholte Aenderungen und (bei <paramref name="cursor"/> ungleich <c>null</c>) den neuen Cursor in einer Transaktion.
    /// Abgeholte Werte werden nicht zurueckgesendet. Felder in <paramref name="forced"/> uebernehmen den Serverstand ohne Zeitvergleich.
    /// </summary>
    Task ApplyPullAsync(
        string key,
        IReadOnlyList<PulledChange> changes,
        long? cursor,
        Guid deviceId,
        IReadOnlySet<FieldRef> forced,
        CancellationToken cancellationToken);

    /// <summary>
    /// Der Cursor war zu alt: verwirft alle Eintraege ohne ausstehende Aenderung und setzt den Cursor auf 0.
    /// Eintraege mit ausstehenden Aenderungen bleiben, damit nichts verloren geht.
    /// </summary>
    Task ResetAsync(string key, CancellationToken cancellationToken);

    Task SaveLastSyncAsync(string key, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>Nach dem Abmelden: vergisst den Abgleichszustand und merkt alle Daten fuer das naechste Konto zum Senden vor.</summary>
    Task ClearAsync(CancellationToken cancellationToken);
}
