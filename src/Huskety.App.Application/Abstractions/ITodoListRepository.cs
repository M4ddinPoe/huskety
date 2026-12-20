using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface ITodoListRepository : ISyncRepository<TodoList>
{
    /// <summary>Speichert die Liste und ihre Aufgaben in einer Transaktion: entweder ganz oder gar nicht.</summary>
    Task SaveWithTasksAsync(TodoList list, IReadOnlyList<TodoTask> tasks, CancellationToken cancellationToken);
}
