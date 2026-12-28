using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class TaskStore(HusketyDbContext db) : TodoStore<StoredTask>(db), ITaskStore
{
    public async Task<IReadOnlyList<StoredTask>> PageAsync(
        Guid ownerId, TaskFilter filter, Guid? after, int take, CancellationToken cancellationToken) =>
        await Paged(Filtered(Alive(ownerId), filter), after, take).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<StoredTask>> ByListAsync(Guid ownerId, Guid listId, CancellationToken cancellationToken) =>
        await Db.Tasks.Where(task => task.OwnerId == ownerId && task.ListId.Value == listId).ToListAsync(cancellationToken);

    /// <summary>Nicht im Papierkorb: weder die Aufgabe selbst noch ihre Liste ist geloescht.</summary>
    protected override IQueryable<StoredTask> Alive(Guid ownerId) =>
        Db.Tasks.Where(task => task.OwnerId == ownerId
            && !task.Deleted.Value
            && !Db.Lists.Any(list => list.Id == task.ListId.Value && list.OwnerId == ownerId && list.Deleted.Value));

    private static IQueryable<StoredTask> Filtered(IQueryable<StoredTask> query, TaskFilter filter)
    {
        if (filter.ListId is { } listId)
        {
            query = query.Where(task => task.ListId.Value == listId);
        }

        if (filter.InboxOnly)
        {
            query = query.Where(task => task.ListId.Value == null);
        }

        if (filter.DueOnOrBefore is { } day)
        {
            query = query.Where(task => !task.Completed.Value && task.DueDate.Value != null && task.DueDate.Value <= day);
        }

        return filter.OverdueAt is { } now ? Overdue(query, now) : query;
    }

    /// <summary>Ueberfaellig: ohne Uhrzeit ab dem Folgetag, mit Uhrzeit ab dieser Uhrzeit (wie in der App).</summary>
    private static IQueryable<StoredTask> Overdue(IQueryable<StoredTask> query, DateTime now)
    {
        var today = DateOnly.FromDateTime(now);
        var clock = TimeOnly.FromDateTime(now);
        return query.Where(task => !task.Completed.Value
            && task.DueDate.Value != null
            && (task.DueDate.Value < today
                || (task.DueDate.Value == today && task.DueTime.Value != null && task.DueTime.Value <= clock)));
    }
}
