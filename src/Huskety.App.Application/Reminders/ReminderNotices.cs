using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Reminders;

/// <summary>Ergaenzt eine faellige Erinnerung um ihre Liste und gibt sie an die Meldungen des Geraets weiter.</summary>
internal sealed class ReminderNotices(ITaskRepository tasks, ITodoListRepository lists, IReminderNotifier notifier)
{
    /// <summary>Meldet nichts, wenn Aufgabe oder Liste inzwischen fehlen oder geloescht sind.</summary>
    public async Task NotifyAsync(PlannedReminderDto reminder, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(reminder.TaskId, cancellationToken);
        if (task is null or { Deleted.Value: true })
        {
            return;
        }

        var list = await lists.FindAsync(task.ListId.Value, cancellationToken);
        if (list is null or { Deleted.Value: true })
        {
            return;
        }

        await notifier.NotifyAsync(
            new ReminderNoticeDto(task.Id, list.Id, task.Title.Value, list.Title.Value, list.IsInbox), cancellationToken);
    }
}
