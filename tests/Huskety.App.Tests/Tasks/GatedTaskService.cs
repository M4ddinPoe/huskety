using Huskety.App.Application.Tasks;

namespace Huskety.App.Tests.Tasks;

/// <summary>Task-Service, dessen Laden und Anlegen der Test gezielt verzoegert oder scheitern laesst.</summary>
internal sealed class GatedTaskService(ITaskService inner) : ITaskService
{
    private readonly Dictionary<Guid, TaskCompletionSource> _loadGates = [];
    private readonly Dictionary<Guid, TaskCompletionSource> _addGates = [];

    private readonly Dictionary<Guid, TaskCompletionSource> _renameGates = [];

    private readonly Dictionary<Guid, TaskCompletionSource> _completeGates = [];

    private readonly Dictionary<Guid, TaskCompletionSource> _deleteGates = [];

    private readonly Dictionary<Guid, TaskCompletionSource> _moveGates = [];

    public bool FailAdd { get; set; }

    /// <summary>Wird nach jedem Lesen aus dem Speicher aufgerufen, noch bevor das Ergebnis zurueckgegeben wird.</summary>
    public Func<Task>? AfterLoad { get; set; }

    public int AddCalls { get; private set; }

    public bool FailSetCompleted { get; set; }

    public bool FailLoad { get; set; }

    public bool FailRename { get; set; }

    public bool FailDelete { get; set; }

    public TaskCompletionSource HoldSetCompleted(Guid id) => _completeGates[id] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource HoldDelete(Guid id) => _deleteGates[id] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource HoldLoad(Guid listId) => _loadGates[listId] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource HoldAdd(Guid listId) => _addGates[listId] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public TaskCompletionSource HoldRename(Guid id) => _renameGates[id] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken)
    {
        if (FailLoad)
        {
            throw new InvalidOperationException("Laden fehlgeschlagen");
        }

        var tasks = await inner.GetTasksAsync(listId, cancellationToken);
        if (AfterLoad is { } afterLoad)
        {
            await afterLoad();
        }

        if (_loadGates.TryGetValue(listId, out var gate))
        {
            await gate.Task;
        }

        return tasks;
    }

    public async Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken)
    {
        AddCalls++;
        if (_addGates.TryGetValue(listId, out var gate))
        {
            await gate.Task;
        }

        return FailAdd
            ? throw new InvalidOperationException("Speichern fehlgeschlagen")
            : await inner.AddAsync(listId, title, cancellationToken);
    }

    public async Task RenameAsync(Guid id, string title, CancellationToken cancellationToken)
    {
        if (_renameGates.TryGetValue(id, out var gate))
        {
            await gate.Task;
        }

        if (FailRename)
        {
            throw new InvalidOperationException("Speichern fehlgeschlagen");
        }

        await inner.RenameAsync(id, title, cancellationToken);
    }

    public async Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken)
    {
        if (_completeGates.TryGetValue(id, out var gate))
        {
            await gate.Task;
        }

        if (FailSetCompleted)
        {
            throw new InvalidOperationException("Speichern fehlgeschlagen");
        }

        await inner.SetCompletedAsync(id, completed, cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (_deleteGates.TryGetValue(id, out var gate))
        {
            await gate.Task;
        }

        if (FailDelete)
        {
            throw new InvalidOperationException("Speichern fehlgeschlagen");
        }

        await inner.DeleteAsync(id, cancellationToken);
    }

    public int MoveCalls { get; private set; }

    public TaskCompletionSource HoldMove(Guid id) => _moveGates[id] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task MoveAsync(Guid id, Guid targetListId, CancellationToken cancellationToken)
    {
        MoveCalls++;
        if (_moveGates.TryGetValue(id, out var gate))
        {
            await gate.Task;
        }

        await inner.MoveAsync(id, targetListId, cancellationToken);
    }

    public Task<DueDto> SetDueAsync(Guid id, DateOnly? day, TimeOnly? clock, CancellationToken cancellationToken) =>
        inner.SetDueAsync(id, day, clock, cancellationToken);

    private readonly Dictionary<Guid, TaskCompletionSource> _sortGates = [];

    public TaskCompletionSource HoldSortRead(Guid listId) => _sortGates[listId] = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public bool FailSortRead { get; set; }

    public async Task<bool> GetSortByDateAsync(Guid listId, CancellationToken cancellationToken)
    {
        if (FailSortRead)
        {
            throw new InvalidOperationException("Lesen fehlgeschlagen");
        }

        var byDate = await inner.GetSortByDateAsync(listId, cancellationToken);
        if (_sortGates.TryGetValue(listId, out var gate))
        {
            await gate.Task;
        }

        return byDate;
    }

    public Task SetSortByDateAsync(Guid listId, bool byDate, CancellationToken cancellationToken) =>
        inner.SetSortByDateAsync(listId, byDate, cancellationToken);

    public bool FailCompletedExpandedWrite { get; set; }

    public Task<bool> GetCompletedExpandedAsync(Guid listId, CancellationToken cancellationToken) =>
        inner.GetCompletedExpandedAsync(listId, cancellationToken);

    public Task SetCompletedExpandedAsync(Guid listId, bool expanded, CancellationToken cancellationToken) =>
        FailCompletedExpandedWrite
            ? Task.FromException(new InvalidOperationException("Speichern fehlgeschlagen"))
            : inner.SetCompletedExpandedAsync(listId, expanded, cancellationToken);

    public bool FailReorder { get; set; }

    public Task ReorderAsync(Guid id, int newIndex, CancellationToken cancellationToken) =>
        FailReorder
            ? throw new InvalidOperationException("Speichern fehlgeschlagen")
            : inner.ReorderAsync(id, newIndex, cancellationToken);
}
