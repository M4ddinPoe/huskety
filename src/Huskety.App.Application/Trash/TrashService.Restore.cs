using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

internal sealed partial class TrashService
{
    public Task RestoreListAsync(Guid id, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            await RestoreListCoreAsync(await RequireListAsync(id, cancellationToken), cancellationToken);
            return true;
        }, cancellationToken);

    public Task RestoreTaskAsync(Guid id, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var task = await RequireTaskAsync(id, cancellationToken);
            var list = await lists.FindAsync(task.ListId.Value, cancellationToken);
            await tasks.SaveAsync(await RestoreTaskInAsync(task, list, cancellationToken), cancellationToken);
            return true;
        }, cancellationToken);

    /// <summary>Alter Ort, wenn die Liste da ist; liegt sie im Papierkorb, kommt sie mit zurueck; sonst der Eingang.</summary>
    private async Task<TodoTask> RestoreTaskInAsync(TodoTask task, TodoList? list, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        if (list is { Deleted.Value: false })
        {
            return task.Restore(now);
        }

        if (list is not null && TrashRules.ListInTrash(list))
        {
            await RestoreListCoreAsync(list, cancellationToken);
            return task.Restore(now);
        }

        var inboxId = await EnsureInboxAsync(cancellationToken);
        var max = await tasks.GetMaxSortOrderAsync(inboxId, cancellationToken);
        return task.MoveToList(inboxId, max is { } last ? last + _sortStep : 0, now).Restore(now);
    }

    /// <summary>Stellt die Liste samt der mit ihr geloeschten Aufgaben her; ein fehlender Ordner wird zur obersten Ebene.</summary>
    private async Task RestoreListCoreAsync(TodoList list, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var cascaded = (await tasks.ListAsync(cancellationToken))
            .Where(task => TrashRules.IsCascadedWith(task, list))
            .Select(task => task.Restore(now))
            .ToList();
        var restored = list.Restore(now);
        if (restored.FolderId.Value is { } folderId && !await FolderExistsAsync(folderId, cancellationToken))
        {
            var next = NextRootSortOrder(await lists.ListAsync(cancellationToken));
            restored = restored.MoveToFolder(null, now).MoveTo(next, now);
        }

        await lists.SaveWithTasksAsync(restored, cascaded, cancellationToken);
    }

    private async Task<bool> FolderExistsAsync(Guid folderId, CancellationToken cancellationToken) =>
        await folders.FindAsync(folderId, cancellationToken) is { Deleted.Value: false };

    private static long NextRootSortOrder(IEnumerable<TodoList> all)
    {
        var sorts = all.Where(list => !list.Deleted.Value && !list.IsInbox && list.FolderId.Value is null)
            .Select(list => list.SortOrder.Value)
            .ToList();
        return sorts.Count == 0 ? 0 : sorts.Max() + _sortStep;
    }

    /// <summary>Legt den Eingang an oder reaktiviert ihn, falls er fehlt (feste Kennung, wie in der Listenverwaltung).</summary>
    private async Task<Guid> EnsureInboxAsync(CancellationToken cancellationToken)
    {
        var id = TodoList.InboxIdFor(LocalUser.Id);
        var inbox = await lists.FindAsync(id, cancellationToken);
        if (inbox is null)
        {
            await lists.SaveAsync(TodoList.CreateInbox(LocalUser.Id, time), cancellationToken);
        }
        else if (inbox.Deleted.Value)
        {
            await lists.SaveAsync(inbox.Restore(time.GetUtcNow()), cancellationToken);
        }

        return id;
    }
}
