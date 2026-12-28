using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface ITaskRepository : ISyncRepository<TodoTask>
{
    /// <summary>Anzahl der nicht geloeschten Aufgaben je Liste; Listen ohne Aufgaben fehlen.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountActiveByListAsync(CancellationToken cancellationToken);

    /// <summary>Hoechster SortOrder der nicht geloeschten Aufgaben einer Liste; null, wenn die Liste keine hat.</summary>
    Task<long?> GetMaxSortOrderAsync(Guid listId, CancellationToken cancellationToken);

    /// <summary>Alle geloeschten Aufgaben im Papierkorb; aktive und endgueltig geloeschte Markierungen (purged, ohne Titel) werden nicht geladen.</summary>
    Task<IReadOnlyList<TodoTask>> ListDeletedAsync(CancellationToken cancellationToken);

    /// <summary>Alle Aufgaben einer Liste, auch geloeschte.</summary>
    Task<IReadOnlyList<TodoTask>> ListByListAsync(Guid listId, CancellationToken cancellationToken);

    /// <summary>Alle nicht geloeschten Aufgaben einer Liste.</summary>
    Task<IReadOnlyList<TodoTask>> ListActiveByListAsync(Guid listId, CancellationToken cancellationToken);

    /// <summary>Alle nicht geloeschten, offenen Aufgaben, die am oder vor <paramref name="day"/> faellig sind.</summary>
    Task<IReadOnlyList<TodoTask>> ListOpenDueUntilAsync(DateOnly day, CancellationToken cancellationToken);

    /// <summary>Alle nicht geloeschten, offenen Aufgaben mit gesetzter Erinnerung.</summary>
    Task<IReadOnlyList<TodoTask>> ListOpenWithReminderAsync(CancellationToken cancellationToken);
}
