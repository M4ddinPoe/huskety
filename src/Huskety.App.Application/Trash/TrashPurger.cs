using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Trash;

/// <summary>
/// Loescht endgueltig: Titel, Notizen und Schritte werden geleert, die Datensaetze bleiben als Loeschmarkierung
/// bestehen, damit andere Geraete das Loeschen erfahren. Laeuft immer unter der Schreibsperre des Aufrufers.
/// Notizen, Schritte und Erinnerungen werden je Aufruf nur einmal gebuendelt geladen.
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

        var byId = victims.ToDictionary(list => list.Id);
        var owned = (await tasks.ListAsync(cancellationToken))
            .Where(task => byId.TryGetValue(task.ListId.Value, out var owner) && !task.IsPurged
                && (!task.Deleted.Value || TrashRules.IsCascadedWith(task, owner)))
            .ToList();
        await PurgeTasksAsync(owned, cancellationToken);
        var now = time.GetUtcNow();
        foreach (var list in victims)
        {
            await lists.SaveAsync(list.Purge(now), cancellationToken);
        }
    }

    private static TodoTask PurgeTask(TodoTask task, DateTimeOffset now) =>
        (task.Deleted.Value ? task : task.MarkDeleted(now)).Purge(now);

    private async Task PurgeNotesAsync(HashSet<Guid> taskIds, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var purged = (await notes.ListAsync(cancellationToken))
            .Where(note => taskIds.Contains(note.TaskId))
            .Select(note => note.Purge(now))
            .ToList();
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
        var deleted = (await reminders.ListAsync(cancellationToken))
            .Where(reminder => taskIds.Contains(reminder.TaskId) && !reminder.Deleted.Value)
            .Select(reminder => reminder.MarkDeleted(now))
            .ToList();
        await reminders.SaveAllAsync(deleted, cancellationToken);
    }
}
