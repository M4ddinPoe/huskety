using Huskety.App.Application.Tasks;

namespace Huskety.App.Tests.Tasks;

/// <summary>Task-Service, dessen Laden und Anlegen der Test gezielt verzoegert oder scheitern laesst.</summary>
internal sealed class GatedTaskService(ITaskService inner) : ITaskService
{
    private readonly Dictionary<Guid, TaskCompletionSource> _loadGates = [];
    private readonly Dictionary<Guid, TaskCompletionSource> _addGates = [];

    public bool FailAdd { get; set; }

    public TaskCompletionSource HoldLoad(Guid listId) => _loadGates[listId] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource HoldAdd(Guid listId) => _addGates[listId] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken)
    {
        var tasks = await inner.GetTasksAsync(listId, cancellationToken);
        if (_loadGates.TryGetValue(listId, out var gate))
        {
            await gate.Task;
        }

        return tasks;
    }

    public async Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken)
    {
        if (_addGates.TryGetValue(listId, out var gate))
        {
            await gate.Task;
        }

        return FailAdd
            ? throw new InvalidOperationException("Speichern fehlgeschlagen")
            : await inner.AddAsync(listId, title, cancellationToken);
    }

    public Task RenameAsync(Guid id, string title, CancellationToken cancellationToken) => inner.RenameAsync(id, title, cancellationToken);

    public Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken) => inner.SetCompletedAsync(id, completed, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => inner.DeleteAsync(id, cancellationToken);
}
