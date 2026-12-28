using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Abstractions;

/// <summary>
/// Speicher fuer aufgehobene Notizfassungen. Angelegt werden sie beim Speichern der Aufgabe (<see cref="StoredTask.TakeKeptVersions"/>),
/// mit der Aufgabe verschwinden sie wieder. Teilt sich die Arbeitseinheit mit den Speichern der Eintraege.
/// </summary>
public interface INoteVersionStore
{
    /// <summary>Die Fassungen einer Aufgabe des Kontos, die neueste zuerst.</summary>
    Task<IReadOnlyList<NoteVersion>> ListAsync(Guid ownerId, Guid taskId, CancellationToken cancellationToken);

    Task<NoteVersion?> FindAsync(Guid ownerId, Guid taskId, Guid versionId, CancellationToken cancellationToken);

    /// <summary>Entfernt eine geladene Fassung. Wirkt mit dem Speichern der Aufgabe.</summary>
    void Remove(NoteVersion version);

    /// <summary>
    /// Entfernt Fassungen, die vor <paramref name="keptBefore"/> aufgehoben wurden (hoechstens <paramref name="batchSize"/>),
    /// und setzt die Zahl an ihren Aufgaben neu. Liefert die Zahl der entfernten Fassungen.
    /// </summary>
    Task<int> ExpireAsync(DateTimeOffset keptBefore, DateTimeOffset now, int batchSize, CancellationToken cancellationToken);
}
