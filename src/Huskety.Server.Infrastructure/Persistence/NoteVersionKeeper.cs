using Huskety.Domain.Sync;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

/// <summary>
/// Legt die Notizfassungen an, die geaenderte Aufgaben aufgehoben haben (<see cref="StoredTask.TakeKeptVersions"/>), und haelt
/// je Aufgabe hoechstens <see cref="NoteVersion.MaxPerTask"/>: die aelteste faellt weg. Laeuft beim Speichern, damit jeder
/// Weg (Abgleich, REST, Wiederherstellen) dieselben Regeln hat.
/// </summary>
internal static class NoteVersionKeeper
{
    public static void Collect(HusketyDbContext db)
    {
        var tasks = db.ChangeTracker.Entries<StoredTask>().Select(entry => entry.Entity).ToList();
        foreach (var version in tasks.SelectMany(task => task.TakeKeptVersions()))
        {
            db.NoteVersions.Add(version);
        }
    }

    /// <summary>Ob neue Fassungen anstehen. Auch ohne geaenderte Aufgabe (die Zahl bleibt bei zehn) muss dann getrimmt werden.</summary>
    public static bool AnyNew(HusketyDbContext db) =>
        db.ChangeTracker.Entries<NoteVersion>().Any(entry => entry.State == EntityState.Added);

    public static async Task TrimAsync(HusketyDbContext db, CancellationToken cancellationToken)
    {
        var added = db.ChangeTracker.Entries<NoteVersion>().Where(entry => entry.State == EntityState.Added).ToList();
        foreach (var taskId in added.Select(entry => entry.Entity.TaskId).Distinct())
        {
            await TrimTaskAsync(db, taskId, added.Where(entry => entry.Entity.TaskId == taskId).Select(entry => entry.Entity).ToList(), cancellationToken);
        }
    }

    private static async Task TrimTaskAsync(
        HusketyDbContext db, Guid taskId, List<NoteVersion> added, CancellationToken cancellationToken)
    {
        var removing = db.ChangeTracker.Entries<NoteVersion>()
            .Where(entry => entry.State == EntityState.Deleted && entry.Entity.TaskId == taskId)
            .Select(entry => entry.Entity.Id)
            .ToList();
        var stored = await db.NoteVersions.AsNoTracking()
            .Where(version => version.TaskId == taskId && !removing.Contains(version.Id))
            .Select(version => new { version.Id, version.KeptAt })
            .ToListAsync(cancellationToken);
        var all = stored.Select(version => (version.Id, version.KeptAt))
            .Concat(added.Select(version => (version.Id, version.KeptAt)))
            .DistinctBy(version => version.Id)
            .OrderBy(version => version.KeptAt)
            .ThenBy(version => version.Id)
            .ToList();
        var excess = all.Take(Math.Max(all.Count - NoteVersion.MaxPerTask, 0)).Select(version => version.Id).ToList();
        foreach (var version in added.Where(version => excess.Contains(version.Id)))
        {
            db.Entry(version).State = EntityState.Detached;
        }

        await db.NoteVersions.Where(version => excess.Contains(version.Id)).ExecuteDeleteAsync(cancellationToken);
    }
}
