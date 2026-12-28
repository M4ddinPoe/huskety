using System.Runtime.ExceptionServices;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Reminders;

/// <summary>Ergaenzt faellige Erinnerungen um ihre Liste und gibt sie an die Meldungen des Geraets weiter.</summary>
internal sealed class ReminderNotices(ITaskRepository tasks, ITodoListRepository lists, IReminderNotifier notifier)
{
    /// <summary>
    /// Meldet jede Erinnerung, deren Aufgabe noch offen ist und in einer vorhandenen Liste liegt. Liest Aufgaben und Listen je
    /// einmal, gleich wie viele es sind. Scheitert eine Meldung, werden die uebrigen trotzdem versucht; der erste Fehler kommt danach.
    /// </summary>
    public async Task NotifyAsync(IReadOnlyCollection<PlannedReminderDto> reminders, CancellationToken cancellationToken)
    {
        if (reminders.Count == 0)
        {
            return;
        }

        var open = (await tasks.ListOpenWithReminderAsync(cancellationToken))
            .Where(task => !task.Deleted.Value)
            .ToDictionary(task => task.Id);
        var shown = (await lists.ListAsync(cancellationToken))
            .Where(list => !list.Deleted.Value)
            .ToDictionary(list => list.Id);
        var failures = new List<Exception>();
        foreach (var reminder in reminders)
        {
            if (open.TryGetValue(reminder.TaskId, out var task) && shown.TryGetValue(task.ListId.Value, out var list))
            {
                var notice = new ReminderNoticeDto(task.Id, list.Id, task.Title.Value, list.Title.Value, list.IsInbox);
                await TryNotifyAsync(notice, failures, cancellationToken);
            }
        }

        if (failures.Count > 0)
        {
            ExceptionDispatchInfo.Throw(failures[0]);
        }
    }

    private async Task TryNotifyAsync(ReminderNoticeDto notice, List<Exception> failures, CancellationToken cancellationToken)
    {
        try
        {
            await notifier.NotifyAsync(notice, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            failures.Add(exception);
        }
    }
}
