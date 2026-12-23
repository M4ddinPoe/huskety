using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

internal sealed partial class TrashService(
    ITaskRepository tasks, ITodoListRepository lists, IFolderRepository folders, TrashPurger purger, WriteGate gate, TimeProvider time)
    : ITrashService
{
    private const long _sortStep = 1000;

    public async Task<TrashDto> GetTrashAsync(CancellationToken cancellationToken)
    {
        var allLists = await lists.ListAsync(cancellationToken);
        var allTasks = await tasks.ListAsync(cancellationToken);
        var trashLists = allLists.Where(TrashRules.ListInTrash).ToDictionary(list => list.Id);
        var (cascadedCounts, singles) = SplitCascaded(allTasks, trashLists);
        var listDtos = trashLists.Values
            .OrderByDescending(list => list.Deleted.UpdatedAt)
            .ThenBy(list => list.Id)
            .Select(list => new TrashListDto(list.Id, list.Title.Value, cascadedCounts.GetValueOrDefault(list.Id), list.Deleted.UpdatedAt))
            .ToList();
        var byId = allLists.ToDictionary(list => list.Id);
        var taskDtos = singles
            .OrderByDescending(task => task.Deleted.UpdatedAt)
            .ThenBy(task => task.Id)
            .Select(task => ToDto(task, byId.GetValueOrDefault(task.ListId.Value)))
            .ToList();
        return new TrashDto(taskDtos, listDtos);
    }

    public Task DeleteTaskPermanentlyAsync(Guid id, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            await purger.PurgeTasksAsync([await RequireTaskAsync(id, cancellationToken)], cancellationToken);
            return true;
        }, cancellationToken);

    public Task DeleteListPermanentlyAsync(Guid id, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            await purger.PurgeListAsync(await RequireListAsync(id, cancellationToken), cancellationToken);
            return true;
        }, cancellationToken);

    public Task EmptyAsync(CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            foreach (var list in (await lists.ListAsync(cancellationToken)).Where(TrashRules.ListInTrash))
            {
                await purger.PurgeListAsync(list, cancellationToken);
            }

            var rest = (await tasks.ListAsync(cancellationToken)).Where(task => task.Deleted.Value && !task.IsPurged).ToList();
            await purger.PurgeTasksAsync(rest, cancellationToken);
            return true;
        }, cancellationToken);

    public Task<int> PurgeExpiredAsync(CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var now = time.GetUtcNow();
            var expiredLists = (await lists.ListAsync(cancellationToken))
                .Where(list => TrashRules.ListInTrash(list) && TrashRules.IsExpired(list.Deleted, now))
                .ToList();
            foreach (var list in expiredLists)
            {
                await purger.PurgeListAsync(list, cancellationToken);
            }

            var expiredTasks = (await tasks.ListAsync(cancellationToken))
                .Where(task => task.Deleted.Value && !task.IsPurged && TrashRules.IsExpired(task.Deleted, now))
                .ToList();
            await purger.PurgeTasksAsync(expiredTasks, cancellationToken);
            return expiredLists.Count + expiredTasks.Count;
        }, cancellationToken);

    private static (Dictionary<Guid, int> Counts, List<TodoTask> Singles) SplitCascaded(
        IEnumerable<TodoTask> allTasks, Dictionary<Guid, TodoList> trashLists)
    {
        var counts = new Dictionary<Guid, int>();
        var singles = new List<TodoTask>();
        foreach (var task in allTasks.Where(task => task.Deleted.Value && !task.IsPurged))
        {
            if (trashLists.TryGetValue(task.ListId.Value, out var owner) && TrashRules.IsCascadedWith(task, owner))
            {
                counts[owner.Id] = counts.GetValueOrDefault(owner.Id) + 1;
            }
            else
            {
                singles.Add(task);
            }
        }

        return (counts, singles);
    }

    private static TrashTaskDto ToDto(TodoTask task, TodoList? list)
    {
        var known = list is { IsPurged: false, IsInbox: false };
        return new TrashTaskDto(task.Id, task.Title.Value, known ? list!.Title.Value : string.Empty, !known, task.Deleted.UpdatedAt);
    }

    private async Task<TodoTask> RequireTaskAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(id, cancellationToken);
        return task is { Deleted.Value: true, IsPurged: false } ? task : throw new KeyNotFoundException("Aufgabe nicht im Papierkorb.");
    }

    private async Task<TodoList> RequireListAsync(Guid id, CancellationToken cancellationToken)
    {
        var list = await lists.FindAsync(id, cancellationToken);
        return list is not null && TrashRules.ListInTrash(list) ? list : throw new KeyNotFoundException("Liste nicht im Papierkorb.");
    }
}
