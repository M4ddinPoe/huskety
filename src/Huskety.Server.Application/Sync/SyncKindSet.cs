using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Sync;

/// <summary>Die drei Eintragsarten fuer einen Abgleich. Merkt sich geladene Eintraege, gilt also nur fuer einen Aufruf.</summary>
internal sealed class SyncKindSet
{
    private readonly Dictionary<string, ISyncKind> _byName;

    public SyncKindSet(IFolderStore folders, IListStore lists, ITaskStore tasks, ISyncStore sync)
    {
        _byName = new[]
        {
            (ISyncKind)new SyncKind<StoredFolder>(SyncKinds.Folder, folders, sync, StoredFolder.Placeholder, FolderSync.Prepare, FolderSync.Read),
            new SyncKind<StoredList>(SyncKinds.List, lists, sync, StoredList.Placeholder, ListSync.Prepare, ListSync.Read),
            new SyncKind<StoredTask>(SyncKinds.Task, tasks, sync, StoredTask.Placeholder, TaskSync.Prepare, TaskSync.Read),
        }.ToDictionary(kind => kind.Name);
    }

    public ISyncKind? Find(string name) => _byName.GetValueOrDefault(name);

    /// <summary>Die Felder eines Eintrags oder einer Loeschmarkierung als Aenderungen.</summary>
    public IEnumerable<PulledChange> Read(object item) =>
        item is Tombstone tombstone ? [Pulled.Purged(tombstone)] : _byName.Values.SelectMany(kind => kind.Read(item));
}
