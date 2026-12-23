using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Today;

internal sealed class TodayService(ITaskRepository tasks, ITodoListRepository lists, INoteRepository notes, TimeProvider time) : ITodayService
{
    public async Task<IReadOnlyList<TodayTaskDto>> GetTodayAsync(CancellationToken cancellationToken)
    {
        var now = time.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(now);
        var visibleLists = (await lists.ListAsync(cancellationToken))
            .Where(list => !list.Deleted.Value)
            .ToDictionary(list => list.Id);
        var due = (await tasks.ListOpenDueUntilAsync(today, cancellationToken))
            .Where(task => IsDue(task, today) && visibleLists.ContainsKey(task.ListId.Value))
            .ToList();
        var withNote = await WithNoteAsync(due.Select(task => task.ListId.Value).Distinct(), cancellationToken);
        return due
            .Select(task => (Task: task, List: visibleLists[task.ListId.Value], Overdue: task.IsOverdue(now)))
            .OrderByDescending(entry => entry.Overdue)
            .ThenBy(entry => entry.Task.DueDate.Value)
            .ThenBy(entry => entry.Task.DueTime.Value ?? TimeOnly.MaxValue)
            .ThenBy(entry => entry.Task.CreatedAt)
            .ThenBy(entry => entry.Task.Id)
            .Select(entry => ToDto(entry.Task, entry.List, entry.Overdue, withNote.Contains(entry.Task.Id)))
            .ToList();
    }

    private async Task<HashSet<Guid>> WithNoteAsync(IEnumerable<Guid> listIds, CancellationToken cancellationToken)
    {
        var result = new HashSet<Guid>();
        foreach (var listId in listIds)
        {
            result.UnionWith(await notes.ListTaskIdsWithNoteAsync(listId, cancellationToken));
        }

        return result;
    }

    private static bool IsDue(TodoTask task, DateOnly today) =>
        !task.Deleted.Value && !task.Completed.Value && task.DueDate.Value is { } day && day <= today;

    private static TodayTaskDto ToDto(TodoTask task, TodoList list, bool overdue, bool hasNote) => new(
        task.Id,
        task.Title.Value,
        list.Id,
        list.Title.Value,
        list.IsInbox,
        list.Color.Value,
        list.Icon.Value,
        task.DueDate.Value.GetValueOrDefault(),
        task.DueTime.Value,
        overdue,
        hasNote);
}
