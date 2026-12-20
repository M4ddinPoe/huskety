namespace Huskety.App.Application.Tasks;

/// <summary>Aufgaben einer Liste anlegen, abhaken, umbenennen und loeschen. Alles wird zuerst lokal gespeichert.</summary>
public interface ITaskService
{
    Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken);

    Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken);

    Task RenameAsync(Guid id, string title, CancellationToken cancellationToken);

    Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken);

    Task DeleteAsync(Guid id, CancellationToken cancellationToken);
}
