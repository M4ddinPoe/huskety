using Huskety.Domain.Todos;

namespace Huskety.App.Application.Abstractions;

public interface IFolderRepository : ISyncRepository<Folder>
{
    /// <summary>Speichert den Ordner und die geaenderten Listen in einer Transaktion: entweder ganz oder gar nicht.</summary>
    Task SaveWithListsAsync(Folder folder, IReadOnlyList<TodoList> lists, CancellationToken cancellationToken);
}
