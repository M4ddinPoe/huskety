using Huskety.App.Application.Tasks;

namespace Huskety.App.Tests.Scan;

/// <summary>Reicht alles an den echten Use Case weiter, laesst aber gezielt das Anlegen oder das Datum scheitern.</summary>
internal sealed class FailingTaskService(ITaskService inner) : ITaskService
{
    /// <summary>Ab diesem Aufruf (1-basiert) scheitert <see cref="AddAsync"/>; null = nie.</summary>
    public int? FailAddFrom { get; set; }

    public bool FailSetDue { get; set; }

    public int AddCalls { get; private set; }

    public Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken) =>
        inner.GetTasksAsync(listId, cancellationToken);

    public Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken)
    {
        AddCalls++;
        return AddCalls >= FailAddFrom ? throw new IOException("Datenbank gesperrt") : inner.AddAsync(listId, title, cancellationToken);
    }

    public Task RenameAsync(Guid id, string title, CancellationToken cancellationToken) =>
        inner.RenameAsync(id, title, cancellationToken);

    public Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken) =>
        inner.SetCompletedAsync(id, completed, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) => inner.DeleteAsync(id, cancellationToken);

    public Task MoveAsync(Guid id, Guid targetListId, CancellationToken cancellationToken) =>
        inner.MoveAsync(id, targetListId, cancellationToken);

    public Task<bool> GetSortByDateAsync(Guid listId, CancellationToken cancellationToken) =>
        inner.GetSortByDateAsync(listId, cancellationToken);

    public Task SetSortByDateAsync(Guid listId, bool byDate, CancellationToken cancellationToken) =>
        inner.SetSortByDateAsync(listId, byDate, cancellationToken);

    public Task<bool> GetCompletedExpandedAsync(Guid listId, CancellationToken cancellationToken) =>
        inner.GetCompletedExpandedAsync(listId, cancellationToken);

    public Task SetCompletedExpandedAsync(Guid listId, bool expanded, CancellationToken cancellationToken) =>
        inner.SetCompletedExpandedAsync(listId, expanded, cancellationToken);

    public Task ReorderAsync(Guid id, int newIndex, CancellationToken cancellationToken) =>
        inner.ReorderAsync(id, newIndex, cancellationToken);

    public Task<DueDto> SetDueAsync(Guid id, DateOnly? day, TimeOnly? clock, CancellationToken cancellationToken) =>
        FailSetDue ? throw new IOException("Datenbank gesperrt") : inner.SetDueAsync(id, day, clock, cancellationToken);
}
