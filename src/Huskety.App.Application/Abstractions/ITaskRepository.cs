using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface ITaskRepository : ISyncRepository<TodoTask>
{
    /// <summary>Anzahl der nicht geloeschten Aufgaben je Liste; Listen ohne Aufgaben fehlen.</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountActiveByListAsync(CancellationToken cancellationToken);

    /// <summary>Hoechster SortOrder der nicht geloeschten Aufgaben einer Liste; null, wenn die Liste keine hat.</summary>
    Task<long?> GetMaxSortOrderAsync(Guid listId, CancellationToken cancellationToken);

    /// <summary>Alle nicht geloeschten Aufgaben einer Liste.</summary>
    Task<IReadOnlyList<TodoTask>> ListActiveByListAsync(Guid listId, CancellationToken cancellationToken);
}
