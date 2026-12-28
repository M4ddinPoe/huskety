using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Reminders;

/// <summary>
/// Wie <see cref="SignalingTaskRepository"/> fuer Listen: Eine geloeschte oder wiederhergestellte Liste nimmt die Erinnerungen
/// ihrer Aufgaben mit bzw. bringt sie zurueck.
/// </summary>
internal sealed class SignalingListRepository(ITodoListRepository inner, LocalDataSignal signal) : ITodoListRepository
{
    public async Task SaveAsync(TodoList entity, CancellationToken cancellationToken)
    {
        await inner.SaveAsync(entity, cancellationToken);
        signal.Raise();
    }

    public async Task SaveAllAsync(IReadOnlyList<TodoList> entities, CancellationToken cancellationToken)
    {
        await inner.SaveAllAsync(entities, cancellationToken);
        signal.Raise();
    }

    public async Task SaveWithTasksAsync(TodoList list, IReadOnlyList<TodoTask> tasks, CancellationToken cancellationToken)
    {
        await inner.SaveWithTasksAsync(list, tasks, cancellationToken);
        signal.Raise();
    }

    public Task<TodoList?> FindAsync(Guid id, CancellationToken cancellationToken) => inner.FindAsync(id, cancellationToken);

    public Task<IReadOnlyList<TodoList>> ListAsync(CancellationToken cancellationToken) => inner.ListAsync(cancellationToken);
}
