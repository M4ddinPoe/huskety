using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>Die drei Eintragsarten fuer einen Abgleich. Merkt sich geladene Eintraege, gilt also nur fuer einen Aufruf.</summary>
internal sealed class SyncKindSet
{
    private readonly Dictionary<string, ISyncKind> _byName;
    private readonly SyncScope _scope;
    private readonly IFolderStore _folders;
    private readonly ITaskStore _tasks;
    private readonly SyncKind<StoredTask> _taskKind;

    public SyncKindSet(IFolderStore folders, IListStore lists, ITaskStore tasks, ISyncStore sync, TimeProvider time)
    {
        _folders = folders;
        _tasks = tasks;
        _scope = new SyncScope(sync);
        _taskKind = new SyncKind<StoredTask>(
            SyncKinds.Task,
            tasks,
            _scope,
            StoredTask.Placeholder,
            (field, value, at, device) => TaskSync.Prepare(field, value, at, device, time.StorageNow()),
            TaskSync.Read);
        _byName = new[]
        {
            (ISyncKind)new SyncKind<StoredFolder>(SyncKinds.Folder, folders, _scope, StoredFolder.Placeholder, FolderSync.Prepare, FolderSync.Read),
            new SyncKind<StoredList>(SyncKinds.List, lists, _scope, StoredList.Placeholder, ListSync.Prepare, ListSync.Read, PurgeTasksOfListAsync),
            _taskKind,
        }.ToDictionary(kind => kind.Name);
        _scope.UseResolver((kind, owner, id, token) => Find(kind)?.ExistsAsync(owner, id, token) ?? Task.FromResult(false));
    }

    public ISyncKind? Find(string name) => _byName.GetValueOrDefault(name);

    /// <summary>
    /// Laedt alles, was der Push anfasst, vorab: je Eintragsart eine Abfrage fuer die Eintraege und eine fuer die vergebenen Ids,
    /// statt je Aenderung eine oder mehrere.
    /// </summary>
    public async Task PreloadAsync(Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        _scope.TakenIds.UnionWith(await _folders.TakenIdsAsync(ids, cancellationToken));
        foreach (var kind in _byName.Values)
        {
            await kind.PreloadAsync(ownerId, ids, cancellationToken);
        }
    }

    /// <summary>
    /// Die Aufgaben einer endgueltig entfernten Liste gehen mit ihr (wie im Server-Job), sonst blieben sie verwaist:
    /// Nichts koennte sie mehr aufraeumen, und eine geloeschte Liste markiert ihre Aufgaben nicht.
    /// </summary>
    private async Task PurgeTasksOfListAsync(Guid ownerId, Guid listId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var task in await _tasks.ByListAsync(ownerId, listId, cancellationToken))
        {
            _taskKind.PurgeWithParent(task, now);
        }
    }

    /// <summary>Die Felder eines Eintrags oder einer Loeschmarkierung als Aenderungen.</summary>
    public IEnumerable<PulledChange> Read(object item) =>
        item is Tombstone tombstone ? [Pulled.Purged(tombstone)] : _byName.Values.SelectMany(kind => kind.Read(item));
}
