using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

/// <summary>
/// Loescht endgueltig: Titel, Notizen und Schritte werden geleert, die Datensaetze bleiben als Loeschmarkierung
/// bestehen, damit andere Geraete das Loeschen erfahren. Laeuft immer unter der Schreibsperre des Aufrufers.
/// Notizen, Schritte und Erinnerungen werden je Aufgabe abgefragt, nie als ganze Tabelle geladen.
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
        await PurgeNotesAsync(victims, now, cancellationToken);
        await PurgeStepsAsync(victims, now, cancellationToken);
        await PurgeRemindersAsync(victims, now, cancellationToken);
        await tasks.SaveAllAsync(victims.Select(task => PurgeTask(task, now)).ToList(), cancellationToken);
    }

    /// <summary>
    /// Loescht die Listen endgueltig samt ihrer Aufgaben: mitgeloeschte und noch aktive (etwa per Sync
    /// dazugekommene). Einzeln vorher geloeschte Aufgaben behalten ihre eigene Frist im Papierkorb.
    /// </summary>
    public async Task PurgeListsAsync(IReadOnlyList<TodoList> victims, CancellationToken cancellationToken)
    {
        if (victims.Count == 0)
        {
            return;
        }

        var owned = new List<TodoTask>();
        foreach (var list in victims)
        {
            owned.AddRange((await tasks.ListByListAsync(list.Id, cancellationToken))
                .Where(task => !task.IsPurged && (!task.Deleted.Value || TrashRules.IsCascadedWith(task, list))));
        }

        await PurgeTasksAsync(owned, cancellationToken);
        var now = time.GetUtcNow();
        foreach (var list in victims)
        {
            await lists.SaveAsync(list.Purge(now), cancellationToken);
        }
    }

    private static TodoTask PurgeTask(TodoTask task, DateTimeOffset now) =>
        (task.Deleted.Value ? task : task.MarkDeleted(now)).Purge(now);

    private async Task PurgeNotesAsync(IReadOnlyList<TodoTask> victims, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var purged = new List<Note>();
        foreach (var task in victims)
        {
            purged.AddRange((await notes.ListByTaskAsync(task.Id, cancellationToken)).Select(note => note.Purge(now)));
        }

        await notes.SaveAllAsync(purged, cancellationToken);
    }

    private async Task PurgeStepsAsync(IReadOnlyList<TodoTask> victims, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var purged = new List<TaskStep>();
        foreach (var task in victims)
        {
            purged.AddRange((await steps.ListByTaskAsync(task.Id, cancellationToken)).Select(step => step.Purge(now)));
        }

        await steps.SaveAllAsync(purged, cancellationToken);
    }

    private async Task PurgeRemindersAsync(IReadOnlyList<TodoTask> victims, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var deleted = new List<Reminder>();
        foreach (var task in victims)
        {
            var open = (await reminders.ListByTaskAsync(task.Id, cancellationToken)).Where(reminder => !reminder.Deleted.Value);
            deleted.AddRange(open.Select(reminder => reminder.MarkDeleted(now)));
        }

        await reminders.SaveAllAsync(deleted, cancellationToken);
    }
}
