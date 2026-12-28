using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Abstractions;

/// <summary>
/// Speicher des Abgleichs: Aenderungsnummern, bekannte Aenderungs-IDs und Loeschmarkierungen.
/// Teilt sich die Arbeitseinheit mit den Speichern der Eintraege (<see cref="ITodoStore{T}"/>).
/// </summary>
public interface ISyncStore
{
    /// <summary>
    /// Beginnt eine Transaktion und sperrt das Konto, damit sich Abgleiche desselben Kontos nicht ueberholen.
    /// Ohne <see cref="ISyncTransaction.CommitAsync"/> wird alles verworfen.
    /// </summary>
    Task<ISyncTransaction> BeginAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Welche der Aenderungen kennt der Server schon? Je Id der begrenzte Zeitstempel, falls er die Zeit begrenzt hat.</summary>
    Task<IReadOnlyDictionary<Guid, DateTimeOffset?>> KnownChangesAsync(Guid ownerId, IReadOnlyCollection<Guid> changeIds, CancellationToken cancellationToken);

    /// <summary>Welche der Eintraege wurden endgueltig entfernt? Je Id mit der Art: nur diese Art gilt als entfernt.</summary>
    Task<IReadOnlySet<(Guid Id, string Kind)>> PurgedAsync(Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    void Add(AppliedChange change);

    void Add(Tombstone tombstone);

    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Hoechste Nummer, die beim Aufraeumen von Loeschmarkierungen entfernt wurde (0, wenn noch nie).</summary>
    Task<long> PrunedUpToAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>Die naechsten Eintraege und Loeschmarkierungen nach Nummer, hoechstens <paramref name="take"/>.</summary>
    Task<IReadOnlyList<SyncEntry>> EntriesAfterAsync(Guid ownerId, long cursor, int take, CancellationToken cancellationToken);

    /// <summary>Entfernt Eintraege im Papierkorb, die vor <paramref name="deletedBefore"/> geloescht wurden, und merkt sie als Loeschmarkierung.</summary>
    Task<int> PurgeDeletedAsync(DateTimeOffset deletedBefore, DateTimeOffset now, int batchSize, CancellationToken cancellationToken);

    /// <summary>
    /// Entfernt Loeschmarkierungen vor <paramref name="removedBefore"/> fuer hoechstens <paramref name="batchSize"/> Konten
    /// und merkt je Konto die hoechste entfernte Nummer. Liefert die Zahl der bearbeiteten Konten (0: nichts mehr zu tun).
    /// </summary>
    Task<int> PruneTombstonesAsync(DateTimeOffset removedBefore, int batchSize, CancellationToken cancellationToken);

    /// <summary>Vergisst Aenderungs-IDs, die vor <paramref name="appliedBefore"/> angewendet wurden.</summary>
    Task<int> ForgetChangesAsync(DateTimeOffset appliedBefore, CancellationToken cancellationToken);
}
