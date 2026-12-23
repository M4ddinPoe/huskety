using Huskety.Domain.Todos;

namespace Huskety.App.Application.Tasks;

internal sealed partial class TaskService
{
    public async Task<bool> GetSortByDateAsync(Guid listId, CancellationToken cancellationToken)
    {
        var list = await lists.FindAsync(listId, cancellationToken);
        return list is { Deleted.Value: false, Sort.Value: TaskSort.ByDate };
    }

    public Task SetSortByDateAsync(Guid listId, bool byDate, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var list = await lists.FindAsync(listId, cancellationToken);
            if (list is null or { Deleted.Value: true })
            {
                throw new KeyNotFoundException("Liste nicht gefunden.");
            }

            var wanted = byDate ? TaskSort.ByDate : TaskSort.Manual;
            if (list.Sort.Value != wanted)
            {
                await lists.SaveAsync(list.SetSort(wanted, time.GetUtcNow()), cancellationToken);
            }

            return true;
        }, cancellationToken);

    public Task ReorderAsync(Guid id, int newIndex, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var moving = await RequireAsync(id, cancellationToken);
            if (moving.Deleted.Value)
            {
                throw new KeyNotFoundException("Aufgabe nicht gefunden.");
            }

            await RequireListAsync(moving.ListId.Value, cancellationToken);
            var ordered = TaskOrder.Manual(await tasks.ListActiveByListAsync(moving.ListId.Value, cancellationToken));
            ordered.RemoveAll(task => task.Id == id);
            ordered.Insert(Math.Clamp(newIndex, 0, ordered.Count), moving);

            var now = time.GetUtcNow();
            var changed = ordered
                .Select((task, index) => (task, wanted: index * _sortStep))
                .Where(entry => entry.task.SortOrder.Value != entry.wanted)
                .Select(entry => entry.task.MoveTo(entry.wanted, now))
                .ToList();
            await tasks.SaveAllAsync(changed, cancellationToken);
            return true;
        }, cancellationToken);
}
