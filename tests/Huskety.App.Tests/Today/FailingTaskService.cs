using Huskety.App.Application.Tasks;

namespace Huskety.App.Tests.Today;

/// <summary>Simuliert Speicherfehler; nur SetCompletedAsync wird von den Tests benutzt.</summary>
internal sealed class FailingTaskService : ITaskService
{
    public Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Speichern fehlgeschlagen.");

    public Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task RenameAsync(Guid id, string title, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task MoveAsync(Guid id, Guid targetListId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<DueDto> SetDueAsync(Guid id, DateOnly? day, TimeOnly? clock, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> GetSortByDateAsync(Guid listId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task SetSortByDateAsync(Guid listId, bool byDate, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<bool> GetCompletedExpandedAsync(Guid listId, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task SetCompletedExpandedAsync(Guid listId, bool expanded, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task ReorderAsync(Guid id, int newIndex, CancellationToken cancellationToken) =>
        throw new NotSupportedException();
}
