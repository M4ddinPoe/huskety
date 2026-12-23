using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface INoteRepository : ISyncRepository<Note>
{
    /// <summary>Die Notiz einer Aufgabe; bevorzugt eine nicht geloeschte, davon die zuletzt geaenderte. Null, wenn es keine gibt.</summary>
    Task<Note?> FindByTaskAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>Alle Notizen einer Aufgabe, auch geloeschte.</summary>
    Task<IReadOnlyList<Note>> ListByTaskAsync(Guid taskId, CancellationToken cancellationToken);

    /// <summary>Kennungen der Aufgaben einer Liste mit einer nicht geloeschten Notiz.</summary>
    Task<IReadOnlySet<Guid>> ListTaskIdsWithNoteAsync(Guid listId, CancellationToken cancellationToken);

    /// <summary>Kennungen der offenen, bis zum Tag faelligen Aufgaben mit einer nicht geloeschten Notiz, ueber alle Listen in einer Abfrage.</summary>
    Task<IReadOnlySet<Guid>> ListOpenDueTaskIdsWithNoteAsync(DateOnly day, CancellationToken cancellationToken);
}
