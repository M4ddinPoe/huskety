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
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM users WHERE \"Id\" = {ownerId} FOR UPDATE", cancellationToken);
        return new SyncTransaction(transaction);
    }

    public async Task<IReadOnlySet<Guid>> KnownChangesAsync(
        Guid ownerId, IReadOnlyCollection<Guid> changeIds, CancellationToken cancellationToken) =>
        (await db.AppliedChanges
            .Where(change => change.OwnerId == ownerId && changeIds.Contains(change.ChangeId))
            .Select(change => change.ChangeId)
            .ToListAsync(cancellationToken)).ToHashSet();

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
        removed += await PurgeAsync(
            db.Lists.Where(item => item.Deleted.Value && item.Deleted.ChangedAt < deletedBefore), SyncKinds.List, now, batchSize, cancellationToken);
        removed += await PurgeAsync(
            db.Tasks.Where(item => item.Deleted.Value && item.Deleted.ChangedAt < deletedBefore), SyncKinds.Task, now, batchSize, cancellationToken);
        return removed;
    }

    public async Task PruneTombstonesAsync(DateTimeOffset removedBefore, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var expired = db.Tombstones.Where(tombstone => tombstone.RemovedAt < removedBefore);
        var highest = await expired
            .GroupBy(tombstone => tombstone.OwnerId)
            .Select(group => new { Owner = group.Key, Number = group.Max(tombstone => EF.Property<long>(tombstone, _number)) })
            .ToListAsync(cancellationToken);
        foreach (var entry in highest)
        {
            var user = await db.Users.FirstAsync(candidate => candidate.Id == entry.Owner, cancellationToken);
            var pruned = db.Entry(user).Property<long>(ChangeNumbers.PrunedUpTo);
            pruned.CurrentValue = Math.Max(pruned.CurrentValue, entry.Number);
        }

        await db.SaveChangesAsync(cancellationToken);
        await expired.ExecuteDeleteAsync(cancellationToken);
        foreach (var entry in highest)
        {
            await RenumberAsync(entry.Owner, entry.Number, cancellationToken);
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
        await MarkAsync(db.Folders, ownerId, upTo, cancellationToken);
        await MarkAsync(db.Lists, ownerId, upTo, cancellationToken);
        await MarkAsync(db.Tasks, ownerId, upTo, cancellationToken);
        await MarkAsync(db.Tombstones, ownerId, upTo, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task MarkAsync<T>(DbSet<T> set, Guid ownerId, long upTo, CancellationToken cancellationToken)
        where T : class
    {
        var rows = await set
            .Where(item => EF.Property<Guid>(item, "OwnerId") == ownerId && EF.Property<long>(item, _number) <= upTo)
            .ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            // Der Wert -1 gilt nur bis zum Speichern: dort vergibt ChangeNumbers die neue Nummer.
            db.Entry(row).Property<long>(_number).CurrentValue = -1;
        }
    }

    private async Task<int> PurgeAsync<T>(
        IQueryable<T> expired, string kind, DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
        where T : class, IOwnedRecord
    {
        var rows = await expired.OrderBy(item => EF.Property<Guid>(item, "Id")).Take(batchSize).ToListAsync(cancellationToken);
        foreach (var row in rows)
        {
            db.Remove(row);
            db.Tombstones.Add(Tombstone.Create(row.Id, row.OwnerId, kind, now));
        }

        await db.SaveChangesAsync(cancellationToken);
        return rows.Count;
    }
}
