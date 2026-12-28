using Huskety.App.Application.Abstractions;

namespace Huskety.App.Application.Reminders;

internal sealed class MissedReminders(
    IReminderPlanner planner, ReminderNoticeLookup notices, IShownReminderStore shown, DesktopReminderStart start, TimeProvider time)
    : IMissedReminders
{
    public async Task<IReadOnlyList<MissedReminderDto>> FindAsync(CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var since = start.StartedAt - MissedReminderWindows.Desktop;
        if (now < since)
        {
            return [];
        }

        // Ab dem Start meldet die Schleife (US-502a); hier nur, was davor faellig war.
        var due = (await planner.GetMissedAsync(now - since, cancellationToken))
            .Where(reminder => reminder.At < start.StartedAt)
            .ToList();
        if (due.Count == 0)
        {
            return [];
        }

        var seen = await shown.FindAsync(due.Select(ShownReminder.Of).ToList(), cancellationToken);
        var found = await notices.FindAsync(cancellationToken);
        var missed = new List<MissedReminderDto>();
        foreach (var reminder in due.Where(reminder => !seen.Contains(ShownReminder.Of(reminder))))
        {
            if (found.TryGetValue(reminder.TaskId, out var notice))
            {
                missed.Add(new MissedReminderDto(notice, reminder.LocalAt));
            }
        }

        return missed;
    }

    public Task MarkShownAsync(IReadOnlyCollection<MissedReminderDto> reminders, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reminders);
        if (reminders.Count == 0)
        {
            return Task.CompletedTask;
        }

        var keys = reminders
            .Select(reminder => new ShownReminder(reminder.Notice.TaskId, DateTime.SpecifyKind(reminder.LocalAt, DateTimeKind.Unspecified)))
            .ToList();
        return shown.AddAsync(keys, time.GetUtcNow(), cancellationToken);
    }
}
