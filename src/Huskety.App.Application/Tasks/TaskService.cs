using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Tasks;

internal sealed class TaskService(
    ITaskRepository tasks, ITodoListRepository lists, INoteRepository notes, IReminderRepository reminders, WriteGate gate, TimeProvider time)
    : ITaskService
{
    private const long _sortStep = 1000;

    public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken)
    {
        var ordered = await OrderedAsync(listId, cancellationToken);
        var withNote = await notes.ListTaskIdsWithNoteAsync(listId, cancellationToken);
        return ordered.Select(task => ToDto(task, withNote.Contains(task.Id))).ToList();
    }

    /// <summary>Pruefen der Liste und Speichern laufen unter der gemeinsamen Sperre, damit keine Aufgabe in einer parallel geloeschten Liste entsteht.</summary>
    public Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken)
    {
        var name = RequireTitle(title);
        return gate.RunAsync(async () =>
        {
            await RequireListAsync(listId, cancellationToken);
            var max = await tasks.GetMaxSortOrderAsync(listId, cancellationToken);
            var task = TodoTask.Create(listId, name, max is { } last ? last + _sortStep : 0, time);
            await tasks.SaveAsync(task, cancellationToken);
            return ToDto(task, false);
        }, cancellationToken);
    }

    public async Task RenameAsync(Guid id, string title, CancellationToken cancellationToken)
    {
        var name = RequireTitle(title);
        await UpdateAsync(id, task => task.Title.Value != name ? task.Rename(name, time.GetUtcNow()) : null, cancellationToken);
    }

    public Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken) =>
        UpdateAsync(id, task => task.Completed.Value != completed ? task.SetCompleted(completed, time.GetUtcNow()) : null, cancellationToken);

    public Task DeleteAsync(Guid id, CancellationToken cancellationToken) =>
        UpdateAsync(id, task => task.MarkDeleted(time.GetUtcNow()), cancellationToken);

    public async Task<DueDto> SetDueAsync(Guid id, DateOnly? day, TimeOnly? clock, CancellationToken cancellationToken)
    {
        if (day is null && clock is not null)
        {
            throw new ArgumentException("Eine Uhrzeit braucht einen Tag.", nameof(clock));
        }

        var due = new DueDto(null, null, false);
        await UpdateAsync(
            id,
            async task =>
            {
                var changed = task.SetDue(day, clock, time.GetUtcNow());
                due = ToDue(changed);
                if (day is null)
                {
                    await RemoveRelativeRemindersAsync(id, cancellationToken);
                }

                return changed;
            },
            cancellationToken);
        return due;
    }

    /// <summary>Eine Erinnerung vor der Faelligkeit braucht einen Faelligkeitstag; faellt er weg, faellt sie mit weg. Feste Erinnerungen bleiben.</summary>
    private async Task RemoveRelativeRemindersAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var all = await reminders.ListByTaskAsync(taskId, cancellationToken);
        var relative = all
            .Where(reminder => !reminder.Deleted.Value && reminder.Trigger.Value.MinutesBefore is not null)
            .Select(reminder => reminder.MarkDeleted(now))
            .ToList();
        if (relative.Count > 0)
        {
            await reminders.SaveAllAsync(relative, cancellationToken);
        }
    }

    /// <summary>Haengt die Aufgabe ans Ende der Zielliste (auch vom und zum Eingang).</summary>
    public Task MoveAsync(Guid id, Guid targetListId, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var task = await RequireAsync(id, cancellationToken);
            await RequireListAsync(task.ListId.Value, cancellationToken);
            await RequireListAsync(targetListId, cancellationToken);
            if (task.ListId.Value != targetListId)
            {
                var max = await tasks.GetMaxSortOrderAsync(targetListId, cancellationToken);
                var moved = task.MoveToList(targetListId, max is { } last ? last + _sortStep : 0, time.GetUtcNow());
                await tasks.SaveAsync(moved, cancellationToken);
            }

            return true;
        }, cancellationToken);

    /// <summary>
    /// Lesen, Pruefen der Liste, Aendern und Speichern laufen unter der gemeinsamen Sperre, damit parallele Aenderungen
    /// und das Loeschen der Liste einander nicht mit veraltetem Stand ueberschreiben.
    /// </summary>
    private Task UpdateAsync(Guid id, Func<TodoTask, TodoTask?> change, CancellationToken cancellationToken) =>
        UpdateAsync(id, task => Task.FromResult(change(task)), cancellationToken);

    private async Task UpdateAsync(Guid id, Func<TodoTask, Task<TodoTask?>> change, CancellationToken cancellationToken) =>
        await gate.RunAsync(async () =>
        {
            var task = await RequireAsync(id, cancellationToken);
            await RequireListAsync(task.ListId.Value, cancellationToken);
            var changed = await change(task);
            if (changed is not null)
            {
                await tasks.SaveAsync(changed, cancellationToken);
            }

            return true;
        }, cancellationToken);

    private TaskDto ToDto(TodoTask task, bool hasNote) => new(
        task.Id,
        task.Title.Value,
        task.Completed.Value,
        hasNote,
        task.DueDate.Value,
        task.DueTime.Value,
        task.IsOverdue(time.GetLocalNow().DateTime),
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(task.CreatedAt, time.LocalTimeZone).DateTime));

    private DueDto ToDue(TodoTask task) =>
        new(task.DueDate.Value, task.DueTime.Value, task.IsOverdue(time.GetLocalNow().DateTime));

    private static string RequireTitle(string title)
    {
        var trimmed = title?.Trim();
        return string.IsNullOrEmpty(trimmed) ? throw new ArgumentException("Der Titel darf nicht leer sein.", nameof(title)) : trimmed;
    }

    private async Task<List<TodoTask>> OrderedAsync(Guid listId, CancellationToken cancellationToken) =>
        (await tasks.ListActiveByListAsync(listId, cancellationToken))
            .OrderBy(task => task.SortOrder.Value)
            .ThenBy(task => task.CreatedAt)
            .ThenBy(task => task.Id)
            .ToList();

    private async Task<TodoTask> RequireAsync(Guid id, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(id, cancellationToken);
        return task is { Deleted.Value: false } ? task : throw new KeyNotFoundException("Aufgabe nicht gefunden.");
    }

    private async Task RequireListAsync(Guid listId, CancellationToken cancellationToken)
    {
        var list = await lists.FindAsync(listId, cancellationToken);
        if (list is null or { Deleted.Value: true })
        {
            throw new KeyNotFoundException("Liste nicht gefunden.");
        }
    }
}
