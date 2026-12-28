using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Reminders;

internal sealed class ReminderService(
    ITaskRepository tasks, WriteGate gate, TimeProvider time, INotificationPermission? permission = null) : IReminderService
{
    public async Task<ReminderDto?> GetAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(taskId, cancellationToken);
        return task is { ReminderAt.Value: { } at } ? ReminderDto.At(DateOnly.FromDateTime(at), TimeOnly.FromDateTime(at)) : null;
    }

    /// <summary>Pruefen der Aufgabe und Speichern laufen unter der gemeinsamen Sperre, damit keine Erinnerung zu einer parallel geloeschten Aufgabe entsteht.</summary>
    public async Task SetAsync(Guid taskId, ReminderDto? reminder, CancellationToken cancellationToken)
    {
        await SaveAsync(taskId, reminder, cancellationToken);
        if (reminder is not null)
        {
            // Erst mit der ersten Erinnerung braucht die App Meldungen (US-501c).
            permission?.RequestOnce();
        }
    }

    private Task SaveAsync(Guid taskId, ReminderDto? reminder, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var task = await tasks.FindAsync(taskId, cancellationToken);
            if (task is null or { Deleted.Value: true })
            {
                throw new KeyNotFoundException("Aufgabe nicht gefunden.");
            }

            var changed = task.SetReminder(reminder is null ? null : ToMoment(reminder, task), time.GetUtcNow());
            if (!ReferenceEquals(changed, task))
            {
                await tasks.SaveAsync(changed, cancellationToken);
            }

            return true;
        }, cancellationToken);

    /// <summary>Erinnerungen sind immer feste Zeitpunkte: "Minuten vor der Faelligkeit" wird hier einmalig umgerechnet.</summary>
    private static DateTime ToMoment(ReminderDto reminder, TodoTask task)
    {
        if (reminder.MinutesBefore is { } minutes)
        {
            if (minutes is < 0 or > IReminderService.MaxMinutesBefore)
            {
                throw new ArgumentException("Der Abstand zur Faelligkeit ist ungueltig.", nameof(reminder));
            }

            return task.DueDate.Value is { } day
                ? day.ToDateTime(task.DueTime.Value ?? DueDefaults.TimeWithoutClock).AddMinutes(-minutes)
                : throw new ArgumentException("Eine Erinnerung vor der Faelligkeit braucht einen Faelligkeitstag.", nameof(reminder));
        }

        return reminder is { Date: { } date, Time: { } clock }
            ? date.ToDateTime(clock)
            : throw new ArgumentException("Eine feste Erinnerung braucht Tag und Uhrzeit.", nameof(reminder));
    }
}
