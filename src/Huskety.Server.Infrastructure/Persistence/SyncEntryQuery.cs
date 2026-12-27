using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>
/// Liest die naechsten Eintraege nach Aenderungsnummer: erst eine <c>UNION ALL</c>-Abfrage nur ueber Nummer, Art und Id
/// (sortiert, mit <c>LIMIT</c>), danach je Art genau die benoetigten Zeilen.
/// </summary>
internal static class SyncEntryQuery
{
    private const string _number = ChangeNumbers.Number;
    private const int _folder = 0;
    private const int _list = 1;
    private const int _task = 2;
    private const int _tombstone = 3;

    public static async Task<IReadOnlyList<SyncEntry>> ReadAsync(
        HusketyDbContext db, Guid ownerId, long cursor, int take, CancellationToken cancellationToken)
    {
        var keys = await Keys(db.Folders, _folder, ownerId, cursor, take)
            .Concat(Keys(db.Lists, _list, ownerId, cursor, take))
            .Concat(Keys(db.Tasks, _task, ownerId, cursor, take))
            .Concat(Keys(db.Tombstones, _tombstone, ownerId, cursor, take))
            .OrderBy(key => key.Number)
            .Take(take)
            .ToListAsync(cancellationToken);
        var items = new Dictionary<(int Kind, Guid Id), object>();
        await LoadAsync(db.Folders, ownerId, keys, _folder, items, cancellationToken);
        await LoadAsync(db.Lists, ownerId, keys, _list, items, cancellationToken);
        await LoadAsync(db.Tasks, ownerId, keys, _task, items, cancellationToken);
        await LoadAsync(db.Tombstones, ownerId, keys, _tombstone, items, cancellationToken);
        // Ein paralleler Push (purged) oder die Pflege kann eine Zeile zwischen den Abfragen entfernt haben:
        // so ein Eintrag bleibt ohne Inhalt in der Seite, damit Cursor und "hasMore" stimmen (die Loeschspur kommt mit
        // einer spaeteren Nummer).
        return keys
            .Select(key => new SyncEntry(key.Number, items.GetValueOrDefault((key.Kind, key.Id))))
            .ToList();
    }

    private static IQueryable<EntryKey> Keys<T>(IQueryable<T> set, int kind, Guid ownerId, long cursor, int take)
        where T : class =>
        set.AsNoTracking()
            .Where(item => EF.Property<Guid>(item, "OwnerId") == ownerId && EF.Property<long>(item, _number) > cursor)
            .OrderBy(item => EF.Property<long>(item, _number))
            .Take(take)
            .Select(item => new EntryKey { Number = EF.Property<long>(item, _number), Kind = kind, Id = EF.Property<Guid>(item, "Id") });

    private static async Task LoadAsync<T>(
        IQueryable<T> set, Guid ownerId, List<EntryKey> keys, int kind, Dictionary<(int Kind, Guid Id), object> items,
        CancellationToken cancellationToken)
        where T : class
    {
        var ids = keys.Where(key => key.Kind == kind).Select(key => key.Id).ToList();
        if (ids.Count == 0)
        {
            return;
        }

        var rows = await set
            .AsNoTracking()
            .Where(item => EF.Property<Guid>(item, "OwnerId") == ownerId && ids.Contains(EF.Property<Guid>(item, "Id")))
            .Select(item => new { Id = EF.Property<Guid>(item, "Id"), Item = item })
            .ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            items[(kind, row.Id)] = row.Item;
        }
    }

    private sealed class EntryKey
    {
        public long Number { get; init; }

        public int Kind { get; init; }

        public Guid Id { get; init; }
    }
}
