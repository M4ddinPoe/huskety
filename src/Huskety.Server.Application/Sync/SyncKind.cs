using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Sync;

/// <summary>Eine Eintragsart im Abgleich: Aenderungen anwenden, entfernen und als Aenderungen lesen.</summary>
internal sealed class SyncKind<T>(
    string name,
    ITodoStore<T> store,
    ISyncStore sync,
    Func<Guid, Guid, DateTimeOffset, T> placeholder,
    Func<string, SyncValue, DateTimeOffset, string, Prepared<T>> prepare,
    Func<T, IEnumerable<PulledChange>> read) : ISyncKind
    where T : class, IOwnedRecord
{
    private readonly Dictionary<Guid, T> _loaded = [];

    public string Name => name;

    public async Task<string?> ApplyAsync(Guid ownerId, SyncChange change, DateTimeOffset at, string device, CancellationToken cancellationToken)
    {
        var prepared = prepare(change.Field, new SyncValue(change.Value), at, device);
        if (prepared.Apply is not { } apply)
        {
            return prepared.Reason;
        }

        var record = await LoadAsync(ownerId, change.Id, cancellationToken);
        if (record is null)
        {
            record = placeholder(change.Id, ownerId, at);
            if (!await store.TryStageAsync(record, cancellationToken))
            {
                return SyncReasons.IdTaken;
            }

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
            store.Remove(record);
            _loaded.Remove(id);
        }
        else if (await store.IsIdTakenAsync(id, cancellationToken))
        {
            // Die Id gehoert einer anderen Art oder einem anderen Konto: dort nichts entfernen, keine Loeschspur anlegen.
            return SyncReasons.IdTaken;
        }

        sync.Add(Tombstone.Create(id, ownerId, name, now));
        return null;
    }

    public IEnumerable<PulledChange> Read(object item) =>
        item is T record ? Pulled.WithoutUnset(read(record)) : [];

    private async Task<T?> LoadAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        if (_loaded.TryGetValue(id, out var known))
        {
            return known;
        }

        var found = await store.FindAsync(ownerId, id, cancellationToken);
        if (found is not null)
        {
            _loaded[id] = found;
        }

        return found;
    }
}
