using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Reminders;

/// <summary>Gibt alles an den eigentlichen Speicher weiter und meldet nach jedem erfolgreichen Speichern <see cref="LocalDataSignal"/>.</summary>
internal sealed class SignalingTaskRepository(ITaskRepository inner, LocalDataSignal signal) : ITaskRepository
{
    public async Task SaveAsync(TodoTask entity, CancellationToken cancellationToken)
    {
        await inner.SaveAsync(entity, cancellationToken);
        signal.Raise();
    }

    public async Task SaveAllAsync(IReadOnlyList<TodoTask> entities, CancellationToken cancellationToken)
    {
        await inner.SaveAllAsync(entities, cancellationToken);
        signal.Raise();
    }

    public Task<TodoTask?> FindAsync(Guid id, CancellationToken cancellationToken) => inner.FindAsync(id, cancellationToken);

    public Task<IReadOnlyList<TodoTask>> ListAsync(CancellationToken cancellationToken) => inner.ListAsync(cancellationToken);

    public Task<IReadOnlyDictionary<Guid, int>> CountActiveByListAsync(CancellationToken cancellationToken) =>
        inner.CountActiveByListAsync(cancellationToken);

    public Task<long?> GetMaxSortOrderAsync(Guid listId, CancellationToken cancellationToken) =>
        inner.GetMaxSortOrderAsync(listId, cancellationToken);

    public Task<IReadOnlyList<TodoTask>> ListDeletedAsync(CancellationToken cancellationToken) =>
        inner.ListDeletedAsync(cancellationToken);

    public Task<IReadOnlyList<TodoTask>> ListByListAsync(Guid listId, CancellationToken cancellationToken) =>
        inner.ListByListAsync(listId, cancellationToken);

    public Task<IReadOnlyList<TodoTask>> ListActiveByListAsync(Guid listId, CancellationToken cancellationToken) =>
        inner.ListActiveByListAsync(listId, cancellationToken);

    public Task<IReadOnlyList<TodoTask>> ListOpenDueUntilAsync(DateOnly day, CancellationToken cancellationToken) =>
        inner.ListOpenDueUntilAsync(day, cancellationToken);

    public Task<IReadOnlyList<TodoTask>> ListOpenWithReminderAsync(CancellationToken cancellationToken) =>
        inner.ListOpenWithReminderAsync(cancellationToken);
}
