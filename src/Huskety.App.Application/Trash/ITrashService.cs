namespace Huskety.App.Application.Trash;

/// <summary>
/// Der Papierkorb: geloeschte Aufgaben und Listen bleiben 30 Tage erhalten und lassen sich zurueckholen.
/// Endgueltig geloescht heisst: Titel, Notizen und Schritte sind entfernt, nur die Loeschmarkierung bleibt fuer den Sync.
/// </summary>
public interface ITrashService
{
    /// <summary>
    /// Alles, was im Papierkorb liegt, neueste Loeschung zuerst. Aufgaben, die mit ihrer Liste geloescht wurden,
    /// erscheinen nicht einzeln, sondern kommen mit der Liste zurueck.
    /// </summary>
    Task<TrashDto> GetTrashAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Holt die Aufgabe an ihren alten Ort zurueck. Liegt ihre Liste im Papierkorb, kommt die Liste mit zurueck;
    /// fehlt die Liste endgueltig, landet die Aufgabe im Eingang.
    /// </summary>
    Task RestoreTaskAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Holt die Liste samt der mit ihr geloeschten Aufgaben zurueck, in ihren alten Ordner;
    /// ist der Ordner geloescht, auf die oberste Ebene.
    /// </summary>
    Task RestoreListAsync(Guid id, CancellationToken cancellationToken);

    Task DeleteTaskPermanentlyAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loescht die Liste und die mit ihr geloeschten Aufgaben endgueltig.</summary>
    Task DeleteListPermanentlyAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>Loescht alles im Papierkorb endgueltig.</summary>
    Task EmptyAsync(CancellationToken cancellationToken);

    /// <summary>Loescht endgueltig, was seit mindestens 30 Tagen im Papierkorb liegt; liefert die Anzahl der Eintraege.</summary>
    Task<int> PurgeExpiredAsync(CancellationToken cancellationToken);
}
