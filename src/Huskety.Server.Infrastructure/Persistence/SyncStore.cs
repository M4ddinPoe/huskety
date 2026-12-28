using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class SyncStore(HusketyDbContext db) : ISyncStore
{
    private const string _number = ChangeNumbers.Number;

    public async Task<ISyncTransaction> BeginAsync(Guid ownerId, CancellationToken cancellationToken)
    {
        var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.LockAccountAsync(ownerId, cancellationToken);
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }

        return new SyncTransaction(transaction);
    }

    public async Task<IReadOnlyDictionary<Guid, DateTimeOffset?>> KnownChangesAsync(
        Guid ownerId, IReadOnlyCollection<Guid> changeIds, CancellationToken cancellationToken) =>
        (await db.AppliedChanges
            .Where(change => change.OwnerId == ownerId && changeIds.Contains(change.ChangeId))
            .Select(change => new { change.ChangeId, change.ClampedAt })
            .ToListAsync(cancellationToken)).ToDictionary(change => change.ChangeId, change => change.ClampedAt);

    public async Task<IReadOnlySet<(Guid Id, string Kind)>> PurgedAsync(
        Guid ownerId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        (await db.Tombstones
            .Where(tombstone => tombstone.OwnerId == ownerId && ids.Contains(tombstone.Id))
            .Select(tombstone => new { tombstone.Id, tombstone.Kind })
            .ToListAsync(cancellationToken)).Select(tombstone => (tombstone.Id, tombstone.Kind)).ToHashSet();

    public void Add(AppliedChange change) => db.AppliedChanges.Add(change);

    public void Add(Tombstone tombstone) => db.Tombstones.Add(tombstone);

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public async Task<long> PrunedUpToAsync(Guid ownerId, CancellationToken cancellationToken) =>
        await db.Users
            .Where(user => user.Id == ownerId)
            .Select(user => EF.Property<long>(user, ChangeNumbers.PrunedUpTo))
            .FirstOrDefaultAsync(cancellationToken);

    public Task<IReadOnlyList<SyncEntry>> EntriesAfterAsync(
        Guid ownerId, long cursor, int take, CancellationToken cancellationToken) =>
        SyncEntryQuery.ReadAsync(db, ownerId, cursor, take, cancellationToken);

    public async Task<int> PurgeDeletedAsync(
        DateTimeOffset deletedBefore, DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        var removed = await PurgeAsync(
            db.Folders.Where(item => item.Deleted.Value && item.Deleted.ChangedAt < deletedBefore), SyncKinds.Folder, now, batchSize, cancellationToken);
        // Die Aufgaben einer Liste gehen mit ihr: zuerst sie, dann die Liste selbst (jeweils mit Loeschmarkierung).
        removed += await PurgeAsync(
            db.Tasks.Where(task => db.Lists.Any(list => list.Id == task.ListId.Value
                && list.OwnerId == task.OwnerId
                && list.Deleted.Value
                && list.Deleted.ChangedAt < deletedBefore)),
            SyncKinds.Task,
            now,
            batchSize,
            cancellationToken);
        // Eine Liste wird erst entfernt, wenn keine Aufgabe mehr auf sie zeigt. Sind es mehr als ein Stapel, bleibt sie fuer
        // den naechsten Lauf stehen, und ihre Aufgaben bleiben so auffindbar (keine verwaisten Zeilen).
        removed += await PurgeAsync(
            db.Lists.Where(item => item.Deleted.Value
                && item.Deleted.ChangedAt < deletedBefore
                && !db.Tasks.Any(task => task.ListId.Value == item.Id && task.OwnerId == item.OwnerId)),
            SyncKinds.List,
            now,
            batchSize,
            cancellationToken);
        removed += await PurgeAsync(
            db.Tasks.Where(item => item.Deleted.Value && item.Deleted.ChangedAt < deletedBefore), SyncKinds.Task, now, batchSize, cancellationToken);
        return removed;
    }

    /// <summary>
    /// Je Aufruf hoechstens <paramref name="batchSize"/> Konten, jedes in einer eigenen kurzen Transaktion unter der Kontosperre.
    /// Die Nummern des Kontos muessen neu vergeben werden (siehe <see cref="RenumberAsync"/>), das ist die Obergrenze des Aufwands.
    /// </summary>
    public async Task<int> PruneTombstonesAsync(DateTimeOffset removedBefore, int batchSize, CancellationToken cancellationToken)
    {
        var owners = await db.Tombstones
            .Where(tombstone => tombstone.RemovedAt < removedBefore)
            .Select(tombstone => tombstone.OwnerId)
            .Distinct()
            .OrderBy(owner => owner)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        foreach (var owner in owners)
        {
            await PruneOwnerAsync(owner, removedBefore, cancellationToken);
        }

        return owners.Count;
    }

    private async Task PruneOwnerAsync(Guid ownerId, DateTimeOffset removedBefore, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.LockAccountAsync(ownerId, cancellationToken);
        var expired = db.Tombstones.Where(tombstone => tombstone.OwnerId == ownerId && tombstone.RemovedAt < removedBefore);
        if (await expired.MaxAsync(tombstone => (long?)EF.Property<long>(tombstone, _number), cancellationToken) is { } upTo)
        {
            await db.Database.ExecuteSqlAsync(
                $"UPDATE users SET \"PrunedUpTo\" = GREATEST(\"PrunedUpTo\", {upTo}) WHERE \"Id\" = {ownerId}", cancellationToken);
            await expired.ExecuteDeleteAsync(cancellationToken);
            await RenumberAsync(ownerId, upTo, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public Task<int> ForgetChangesAsync(DateTimeOffset appliedBefore, CancellationToken cancellationToken) =>
        db.AppliedChanges.Where(change => change.AppliedAt < appliedBefore).ExecuteDeleteAsync(cancellationToken);

    /// <summary>
    /// Gibt allen Eintraegen mit Nummern bis <paramref name="upTo"/> neue, hoehere Nummern. Danach liegt jeder vorhandene
    /// Eintrag ueber dem Stichtag: Wer von vorn abholt, kommt nie unter den Stichtag und bekommt kein zweites Reset.
    /// </summary>
    private async Task RenumberAsync(Guid ownerId, long upTo, CancellationToken cancellationToken)
    {
        foreach (var table in new[] { "folders", "lists", "tasks", "tombstones" })
        {
            await RenumberTableAsync(table, ownerId, upTo, cancellationToken);
        }
    }

    /// <summary>
    /// Eine einzige SQL-Anweisung je Tabelle, ohne Entities zu laden: erhoeht den Zaehler des Kontos um die Zahl der
    /// betroffenen Zeilen und vergibt die neuen Nummern in der alten Reihenfolge.
    /// </summary>
    private async Task RenumberTableAsync(string table, Guid ownerId, long upTo, CancellationToken cancellationToken)
    {
        // Tabellennamen sind feste Literale aus RenumberAsync, keine Eingaben.
#pragma warning disable EF1002
        await db.Database.ExecuteSqlRawAsync(
            $$"""
            WITH old AS (
                SELECT ctid AS row_id, row_number() OVER (ORDER BY change_number) AS n
                FROM {{table}} WHERE owner_id = {0} AND change_number <= {1}
            ),
            reserved AS (
                UPDATE users SET "ChangeCounter" = "ChangeCounter" + (SELECT count(*) FROM old)
                WHERE "Id" = {0} RETURNING "ChangeCounter" - (SELECT count(*) FROM old) AS start_number
            )
            UPDATE {{table}} AS target SET change_number = reserved.start_number + old.n
            FROM old, reserved WHERE target.ctid = old.row_id
            """,
            [ownerId, upTo],
            cancellationToken);
#pragma warning restore EF1002
    }

    /// <summary>
    /// Erst die Konten der Kandidaten sperren (aufsteigend, gegen Deadlocks), dann die Kandidaten unter der Sperre
    /// erneut mit dem Loeschpraedikat lesen. Wiederherstellen und Aendern ueber REST sperren das Konto vor dem Lesen
    /// (<see cref="ITodoStore{T}.FindForUpdateAsync"/>): Was hier noch als geloescht gilt, wurde nicht gerade wiederhergestellt.
    /// </summary>
    private async Task<int> PurgeAsync<T>(
        IQueryable<T> expired, string kind, DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
        where T : class, IOwnedRecord
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var owners = (await expired
                .OrderBy(item => EF.Property<Guid>(item, "Id"))
                .Take(batchSize)
                .Select(item => EF.Property<Guid>(item, "OwnerId"))
                .ToListAsync(cancellationToken))
            .Distinct()
            .Order()
            .ToList();
        foreach (var owner in owners)
        {
            await db.LockAccountAsync(owner, cancellationToken);
        }

        var rows = await expired
            .Where(item => owners.Contains(EF.Property<Guid>(item, "OwnerId")))
            .OrderBy(item => EF.Property<Guid>(item, "Id"))
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            db.Remove(row);
            db.Tombstones.Add(Tombstone.Create(row.Id, row.OwnerId, kind, now));
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return rows.Count;
    }
}
