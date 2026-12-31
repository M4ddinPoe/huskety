using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Abstractions;

/// <summary>
/// Speicher fuer Eintraege eines Kontos. Jeder Zugriff nennt das Konto, fremde Eintraege werden nie geliefert.
/// Alle Speicher eines Aufrufs teilen sich eine Arbeitseinheit: <see cref="SaveAsync"/> speichert alles auf einmal.
/// </summary>
public interface ITodoStore<T>
    where T : IOwnedRecord
{
    /// <summary>Sucht einen Eintrag des Kontos, auch im Papierkorb.</summary>
    Task<T?> FindAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Wie <see cref="FindAsync"/>, sperrt aber zuerst das Konto bis <see cref="SaveAsync"/> (bzw. bis zum Ende der Arbeitseinheit).
    /// Fuer Aenderungen: So liest man nie einen Stand, den die Pflege (endgueltiges Entfernen) danach unter der Sperre entfernt.
    /// </summary>
    Task<T?> FindForUpdateAsync(Guid ownerId, Guid id, CancellationToken cancellationToken);

    /// <summary>Sucht mehrere Eintraege des Kontos in einer Abfrage, auch im Papierkorb. Unbekannte Ids fehlen im Ergebnis.</summary>
    Task<IReadOnlyList<T>> FindManyAsync(Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Eintraege des Kontos ausserhalb des Papierkorbs, nach Id aufsteigend, nach <paramref name="after"/>.</summary>
    Task<IReadOnlyList<T>> PageAsync(Guid ownerId, Guid? after, int take, CancellationToken cancellationToken);

    /// <summary>Alle Eintraege des Kontos ausserhalb des Papierkorbs, nach Id aufsteigend, in einer Abfrage und nur zum Lesen.</summary>
    Task<IReadOnlyList<T>> AllAsync(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Legt einen Eintrag an und speichert sofort. Gibt false zurueck, wenn die Id schon vergeben ist
    /// (bei irgendeinem Konto, in irgendeiner Eintragsart, auch als Loeschspur).
    /// </summary>
    Task<bool> TryAddAsync(T item, CancellationToken cancellationToken);

    /// <summary>Wie <see cref="TryAddAsync"/>, speichert aber nicht: wirkt erst mit <see cref="SaveAsync"/>.</summary>
    Task<bool> TryStageAsync(T item, CancellationToken cancellationToken);

    /// <summary>
    /// Welche der Ids schon vergeben sind (wie <see cref="IsIdTakenAsync"/>), in einer Abfrage. Haelt die gemeinsame Sperre
    /// der Id-Vergabe bis zum Ende der Arbeitseinheit; wer die Ids danach mit <see cref="Stage"/> anlegt, muss nicht erneut pruefen.
    /// </summary>
    Task<IReadOnlySet<Guid>> TakenIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Legt einen Eintrag ohne Pruefung der Id an (vorher mit <see cref="TakenIdsAsync"/> geprueft). Wirkt mit <see cref="SaveAsync"/>.</summary>
    void Stage(T item);

    /// <summary>Ob die Id schon vergeben ist (bei irgendeinem Konto, in irgendeiner Eintragsart, auch als Loeschspur).</summary>
    Task<bool> IsIdTakenAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Entfernt einen geladenen Eintrag endgueltig. Wirkt mit <see cref="SaveAsync"/>.</summary>
    void Remove(T item);

    /// <summary>Speichert Aenderungen an geladenen Eintraegen.</summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
