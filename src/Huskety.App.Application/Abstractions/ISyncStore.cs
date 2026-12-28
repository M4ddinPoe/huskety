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
    /// bleibt es vorgemerkt. Abgelehnte Aenderungen wandern dauerhaft (auch ueber einen Neustart) in die Liste "Nicht abgeglichen";
    /// eine spaeter bestaetigte Aenderung desselben Feldes entfernt den Eintrag. Gibt die abgelehnten Aenderungen zurueck.
    /// </summary>
    Task<IReadOnlyList<SyncRejection>> AcknowledgeAsync(IReadOnlyList<ChangeResult> results, CancellationToken cancellationToken);

    /// <summary>Die Liste "Nicht abgeglichen": abgelehnte Aenderungen, die der Nutzer weder erneut gesendet noch verworfen hat.</summary>
    Task<IReadOnlyList<SyncRejection>> GetRejectedAsync(CancellationToken cancellationToken);

    /// <summary>Nimmt die Aenderung aus der Liste und merkt das Feld mit seinem lokalen Wert neu zum Senden vor.</summary>
    Task RetryAsync(SyncRejection rejection, CancellationToken cancellationToken);

    /// <summary>
    /// Verwirft die Aenderung: Sie bleibt bis <see cref="CompleteDiscardAsync"/> gemerkt (auch ueber einen Neustart), damit der
    /// Serverstand des Feldes sicher geholt wird, selbst wenn der Abruf jetzt scheitert.
    /// </summary>
    Task DiscardAsync(SyncRejection rejection, CancellationToken cancellationToken);

    /// <summary>Verworfene Aenderungen, deren Serverstand noch geholt werden muss.</summary>
    Task<IReadOnlyList<SyncRejection>> GetDiscardedAsync(CancellationToken cancellationToken);

    /// <summary>Der Serverstand der verworfenen Aenderungen ist uebernommen: entfernt sie.</summary>
    Task CompleteDiscardAsync(IReadOnlyList<SyncRejection> discarded, CancellationToken cancellationToken);

    /// <summary>Der gemerkte Cursor des Kontos (0 am Anfang) und der Zeitpunkt des letzten Abgleichs.</summary>
    Task<(long Cursor, DateTimeOffset? LastSyncAt)> GetCheckpointAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// Speichert abgeholte Aenderungen und (bei <paramref name="cursor"/> ungleich <c>null</c>) den neuen Cursor in einer Transaktion.
    /// Abgeholte Werte werden nicht zurueckgesendet. Felder in <paramref name="forced"/> uebernehmen den Serverstand ohne Zeitvergleich.
    /// Meldet, ob sich dadurch lokal etwas geaendert hat (die eigenen, schon bekannten Aenderungen zaehlen nicht).
    /// </summary>
    Task<bool> ApplyPullAsync(
        string key,
        IReadOnlyList<PulledChange> changes,
        long? cursor,
        Guid deviceId,
        IReadOnlySet<FieldRef> forced,
        CancellationToken cancellationToken);

    /// <summary>
    /// Der Cursor war zu alt: verwirft alle Eintraege ohne ausstehende Aenderung und setzt den Cursor auf 0.
    /// Eintraege mit ausstehenden oder noch nicht entschiedenen abgelehnten Aenderungen bleiben, damit nichts verloren geht.
    /// </summary>
    Task ResetAsync(string key, CancellationToken cancellationToken);

    Task SaveLastSyncAsync(string key, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>
    /// US-409: Muss der Nutzer fuer das Konto noch waehlen, was mit den lokalen Eintraegen geschieht? Liefert dann die Zahl
    /// der lokalen Aufgaben (ohne Papierkorb), sonst <c>null</c>. Gibt es lokal nichts (ausser dem Eingang), gilt die Wahl
    /// als getroffen und wird gespeichert. Die Wahl haengt am Abgleichszustand des Kontos und gilt nach dem Abmelden neu.
    /// </summary>
    Task<int?> CountUndecidedAsync(string key, CancellationToken cancellationToken);

    /// <summary>"Uebernehmen": merkt die Wahl. Die lokalen Eintraege sind schon mit ihren IDs vorgemerkt und gehen beim Abgleich hinaus.</summary>
    Task AdoptLocalAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// "Verwerfen": entfernt in einer Transaktion alle lokalen Ordner, Listen (ausser dem Eingang), Aufgaben samt Schritten
    /// sowie die Warteschlange und merkt die Wahl. Danach holt der Abgleich den Stand des Kontos. Ist die Wahl schon getroffen,
    /// geschieht nichts.
    /// </summary>
    Task DiscardLocalAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// Konto ohne Abmelden verloren (etwa ein Speicherfehler beim Anmelden): vergisst den Abgleichszustand und merkt alle Daten
    /// fuer das naechste Konto zum Senden vor. Beim Abmelden gilt stattdessen <see cref="EraseAsync"/>.
    /// </summary>
    Task ClearAsync(CancellationToken cancellationToken);

    /// <summary>
    /// US-410: Abmelden. Entfernt in einer Transaktion alle Ordner, Listen (auch den Eingang), Aufgaben samt Schritten, Notizen,
    /// Erinnerungen und Listenmitgliedern sowie Warteschlange, abgelehnte Aenderungen und Abgleichszustand. Danach ist die Datenbank wie bei einer neuen
    /// Installation; die Geraete-ID bleibt.
    /// </summary>
    Task EraseAsync(CancellationToken cancellationToken);
}
