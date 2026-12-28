using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Sync;

/// <summary>Eine Eintragsart im Abgleich: Aenderungen anwenden, entfernen und als Aenderungen lesen.</summary>
internal sealed class SyncKind<T>(
    string name,
    ITodoStore<T> store,
    SyncScope scope,
    Func<Guid, Guid, DateTimeOffset, T> placeholder,
    Func<string, SyncValue, DateTimeOffset, string, Prepared<T>> prepare,
    Func<T, IEnumerable<PulledChange>> read,
    Func<Guid, Guid, DateTimeOffset, CancellationToken, Task>? afterPurge = null) : ISyncKind
    where T : class, IOwnedRecord
{
    private readonly Dictionary<Guid, T> _loaded = [];
    private readonly HashSet<Guid> _absent = [];

    public string Name => name;

    public async Task PreloadAsync(Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        foreach (var record in await store.FindManyAsync(ownerId, ids, cancellationToken))
        {
            _loaded[record.Id] = record;
        }

        _absent.UnionWith(ids.Where(id => !_loaded.ContainsKey(id)));
    }

    public async Task<bool> ExistsAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        await LoadAsync(ownerId, id, cancellationToken) is not null;

    public async Task<string?> ApplyAsync(Guid ownerId, SyncChange change, DateTimeOffset at, string device, CancellationToken cancellationToken)
    {
        var prepared = prepare(change.Field, new SyncValue(change.Value), at, device);
        if (prepared.Apply is not { } apply)
        {
            return prepared.Reason;
        }

        // Bewusste Einschraenkung: Referenzen werden zum Zeitpunkt der Aenderung geprueft. Der referenzierte Eintrag muss
        // also bereits existieren oder weiter vorn in derselben Sendung angelegt werden (siehe ChangeResult).
        if (prepared.Target is { } target && !await scope.ExistsAsync(ownerId, target, cancellationToken))
        {
            return SyncReasons.UnknownReference;
        }

        var record = await LoadAsync(ownerId, change.Id, cancellationToken);
        if (record is null)
        {
            // Alle Ids der Sendung wurden vorab geprueft (PreloadAsync): was vergeben und nicht unser Eintrag ist, gehoert anderen.
            if (!scope.TakenIds.Add(change.Id))
            {
                return SyncReasons.IdTaken;
            }

            record = placeholder(change.Id, ownerId, at);
            store.Stage(record);
            _loaded[change.Id] = record;
        }

        apply(record);
        return null;
    }

    public async Task<string?> PurgeAsync(Guid ownerId, Guid id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var record = await LoadAsync(ownerId, id, cancellationToken);
        if (record is { Deleted.Value: false })
        {
            return SyncReasons.NotDeleted;
        }

        if (record is not null)
        {
            Forget(record);
        }
        else if (scope.TakenIds.Contains(id))
        {
            // Die Id gehoert einer anderen Art oder einem anderen Konto: dort nichts entfernen, keine Loeschspur anlegen.
            return SyncReasons.IdTaken;
        }

        scope.Sync.Add(Tombstone.Create(id, ownerId, name, now));
        scope.TakenIds.Add(id);
        if (afterPurge is not null)
        {
            await afterPurge(ownerId, id, now, cancellationToken);
        }

        return null;
    }

    /// <summary>Entfernt einen geladenen Eintrag ohne Pruefung des Papierkorbs (Folge der Entfernung seiner Liste), mit Loeschmarkierung.</summary>
    public void PurgeWithParent(T record, DateTimeOffset now)
    {
        Forget(record);
        scope.Sync.Add(Tombstone.Create(record.Id, record.OwnerId, name, now));
        scope.TakenIds.Add(record.Id);
    }

    public async Task<DateTimeOffset?> LatestStampAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        await LoadAsync(ownerId, id, cancellationToken) is { } record
            ? read(record).Select(change => (DateTimeOffset?)change.ChangedAt).Max()
            : null;

    public IEnumerable<PulledChange> Read(object item) =>
        item is T record ? Pulled.WithoutUnset(read(record)) : [];

    private void Forget(T record)
    {
        store.Remove(record);
        _loaded.Remove(record.Id);
        _absent.Add(record.Id);
    }

    private async Task<T?> LoadAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        if (_loaded.TryGetValue(id, out var known))
        {
            return known;
        }

        if (_absent.Contains(id))
        {
            return null;
        }

        var found = await store.FindAsync(ownerId, id, cancellationToken);
        if (found is not null)
        {
            _loaded[id] = found;
        }
        else
        {
            _absent.Add(id);
        }

        return found;
    }
}
