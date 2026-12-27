using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Abstractions;

public interface ITaskStore : ITodoStore<StoredTask>
{
    /// <summary>Aufgaben ausserhalb des Papierkorbs, die zum Filter passen, nach Id aufsteigend.</summary>
    Task<IReadOnlyList<StoredTask>> PageAsync(
        Guid ownerId, TaskFilter filter, Guid? after, int take, CancellationToken cancellationToken);

    /// <summary>Alle Aufgaben einer Liste, auch die im Papierkorb.</summary>
    Task<IReadOnlyList<StoredTask>> InListAsync(Guid ownerId, Guid listId, CancellationToken cancellationToken);
}
