using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

/// <summary>
/// Loescht endgueltig: Titel, Notizen und Schritte werden geleert, die Datensaetze bleiben als Loeschmarkierung
/// bestehen, damit andere Geraete das Loeschen erfahren. Laeuft immer unter der Schreibsperre des Aufrufers.
/// </summary>
internal sealed class TrashPurger(
    ITaskRepository tasks, ITodoListRepository lists, INoteRepository notes, IStepRepository steps, IReminderRepository reminders, TimeProvider time)
{
    public async Task PurgeTasksAsync(IReadOnlyList<TodoTask> victims, CancellationToken cancellationToken)
    {
        if (victims.Count == 0)
        {
            return;
        }

        var now = time.GetUtcNow();
        var ids = victims.Select(task => task.Id).ToHashSet();
        await PurgeNotesAsync(ids, now, cancellationToken);
        await PurgeStepsAsync(ids, now, cancellationToken);
        await PurgeRemindersAsync(ids, now, cancellationToken);
        await tasks.SaveAllAsync(victims.Select(task => task.Purge(now)).ToList(), cancellationToken);
    }

    public async Task PurgeListAsync(TodoList list, CancellationToken cancellationToken)
    {
        var cascaded = (await tasks.ListAsync(cancellationToken))
            .Where(task => TrashRules.IsCascadedWith(task, list))
            .ToList();
        await PurgeTasksAsync(cascaded, cancellationToken);
        await lists.SaveAsync(list.Purge(time.GetUtcNow()), cancellationToken);
    }

    private async Task PurgeNotesAsync(HashSet<Guid> taskIds, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var purged = new List<Note>();
        foreach (var id in taskIds)
        {
            purged.AddRange((await notes.ListByTaskAsync(id, cancellationToken)).Select(note => note.Purge(now)));
        }

        await notes.SaveAllAsync(purged, cancellationToken);
    }

    private async Task PurgeStepsAsync(HashSet<Guid> taskIds, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var purged = (await steps.ListAsync(cancellationToken))
            .Where(step => taskIds.Contains(step.TaskId))
            .Select(step => step.Purge(now))
            .ToList();
        await steps.SaveAllAsync(purged, cancellationToken);
    }

    private async Task PurgeRemindersAsync(HashSet<Guid> taskIds, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var deleted = new List<Reminder>();
        foreach (var id in taskIds)
        {
            deleted.AddRange((await reminders.ListByTaskAsync(id, cancellationToken))
                .Where(reminder => !reminder.Deleted.Value)
                .Select(reminder => reminder.MarkDeleted(now)));
        }

        await reminders.SaveAllAsync(deleted, cancellationToken);
    }
}
