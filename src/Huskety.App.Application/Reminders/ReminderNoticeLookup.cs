using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Reminders;

/// <summary>Liest zu offenen Aufgaben mit Erinnerung, was ihre Meldung zeigt (Aufgabe und Liste).</summary>
internal sealed class ReminderNoticeLookup(ITaskRepository tasks, ITodoListRepository lists)
{
    /// <summary>Je Aufgabe die Meldung; Aufgaben im Papierkorb oder in einer geloeschten Liste fehlen.</summary>
    public async Task<IReadOnlyDictionary<Guid, ReminderNoticeDto>> FindAsync(CancellationToken cancellationToken)
    {
        var shown = (await lists.ListAsync(cancellationToken))
            .Where(list => !list.Deleted.Value)
            .ToDictionary(list => list.Id);
        var notices = new Dictionary<Guid, ReminderNoticeDto>();
        foreach (var task in await tasks.ListOpenWithReminderAsync(cancellationToken))
        {
            if (!task.Deleted.Value && shown.TryGetValue(task.ListId.Value, out var list))
            {
                notices[task.Id] = new ReminderNoticeDto(task.Id, list.Id, task.Title.Value, list.Title.Value, list.IsInbox);
            }
        }

        return notices;
    }
}
