using Huskety.Contracts;

namespace Huskety.Server.Application.Todos;

/// <summary>Aufgehobene Fassungen der Notiz einer Aufgabe lesen und wiederherstellen. Gilt immer nur fuer das Konto des Aufrufers.</summary>
public interface INoteVersionUseCase
{
    /// <summary>Die Fassungen, die neueste zuerst. Aufgaben im Papierkorb gelten als nicht vorhanden.</summary>
    Task<TodoResult<IReadOnlyList<NoteVersionResponse>>> ListAsync(Actor actor, Guid taskId, CancellationToken cancellationToken);

    /// <summary>
    /// Setzt die Fassung als neue Aenderung mit aktuellem Zeitstempel und der Kennung des Aufrufers. Die bisherige Notiz
    /// wird selbst als Fassung aufgehoben.
    /// </summary>
    Task<TodoResult<TaskResponse>> RestoreAsync(Actor actor, Guid taskId, Guid versionId, CancellationToken cancellationToken);
}
