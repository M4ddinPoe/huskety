using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class NoteVersionStore(HusketyDbContext db) : INoteVersionStore
{
    public async Task<IReadOnlyList<NoteVersion>> ListAsync(Guid ownerId, Guid taskId, CancellationToken cancellationToken) =>
        await db.NoteVersions
            .Where(version => version.OwnerId == ownerId && version.TaskId == taskId)
            .OrderByDescending(version => version.KeptAt)
            .ThenByDescending(version => version.Id)
            .ToListAsync(cancellationToken);

    public Task<NoteVersion?> FindAsync(Guid ownerId, Guid taskId, Guid versionId, CancellationToken cancellationToken) =>
        db.NoteVersions.FirstOrDefaultAsync(
            version => version.Id == versionId && version.TaskId == taskId && version.OwnerId == ownerId, cancellationToken);

    public void Remove(NoteVersion version) => db.NoteVersions.Remove(version);

    /// <summary>
    /// Wie das Entfernen im Papierkorb: erst die Konten sperren (aufsteigend), dann unter der Sperre lesen. So ueberholt der
    /// Ablauf keine Wiederherstellung, die dieselbe Fassung gerade verbraucht.
    /// </summary>
    public async Task<int> ExpireAsync(DateTimeOffset keptBefore, DateTimeOffset now, int batchSize, CancellationToken cancellationToken)
    {
        var expired = db.NoteVersions.Where(version => version.KeptAt < keptBefore);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var owners = (await expired.OrderBy(version => version.Id).Take(batchSize).Select(version => version.OwnerId).ToListAsync(cancellationToken))
            .Distinct()
            .Order()
            .ToList();
        foreach (var owner in owners)
        {
            await db.LockAccountAsync(owner, cancellationToken);
        }

        var rows = await expired
            .Where(version => owners.Contains(version.OwnerId))
            .OrderBy(version => version.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);
        await RecountAsync(rows, now, cancellationToken);
        db.NoteVersions.RemoveRange(rows);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return rows.Count;
    }

    /// <summary>Setzt die Zahl an den betroffenen Aufgaben auf das, was nach dem Entfernen bleibt. Das Speichern vergibt die neue Nummer.</summary>
    private async Task RecountAsync(List<NoteVersion> removed, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var removedIds = removed.Select(version => version.Id).ToList();
        var taskIds = removed.Select(version => version.TaskId).Distinct().ToList();
        var tasks = await db.Tasks.Where(task => taskIds.Contains(task.Id)).ToListAsync(cancellationToken);
        var remaining = (await db.NoteVersions
                .Where(version => taskIds.Contains(version.TaskId) && !removedIds.Contains(version.Id))
                .GroupBy(version => version.TaskId)
                .Select(group => new { TaskId = group.Key, Count = group.Count() })
                .ToListAsync(cancellationToken))
            .ToDictionary(group => group.TaskId, group => group.Count);
        foreach (var task in tasks)
        {
            task.SetNoteVersionCount(remaining.GetValueOrDefault(task.Id), now);
        }
    }
}
