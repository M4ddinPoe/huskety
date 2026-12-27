using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Abstractions;

public interface IListStore : ITodoStore<StoredList>
{
    /// <summary>Alle Listen eines Ordners, auch die im Papierkorb.</summary>
    Task<IReadOnlyList<StoredList>> InFolderAsync(Guid ownerId, Guid folderId, CancellationToken cancellationToken);
}
