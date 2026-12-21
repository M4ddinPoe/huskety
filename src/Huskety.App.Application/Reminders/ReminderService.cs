using Huskety.App.Application.Abstractions;
using Huskety.Domain.Todos;

namespace Huskety.App.Application.Reminders;

internal sealed class ReminderService(IReminderRepository reminders, ITaskRepository tasks, WriteGate gate, TimeProvider time)
    : IReminderService
{
    public async Task<ReminderDto?> GetAsync(Guid taskId, CancellationToken cancellationToken)
    {
        var all = await reminders.ListByTaskAsync(taskId, cancellationToken);
        return all is [{ Deleted.Value: false } first, ..] ? ToDto(first.Trigger.Value) : null;
    }

    /// <summary>Pruefen der Aufgabe und Speichern laufen unter der gemeinsamen Sperre, damit keine Erinnerung zu einer parallel geloeschten Aufgabe entsteht.</summary>
    public Task SetAsync(Guid taskId, ReminderDto? reminder, CancellationToken cancellationToken) =>
        gate.RunAsync(async () =>
        {
            var task = await tasks.FindAsync(taskId, cancellationToken);
            if (task is null or { Deleted.Value: true })
            {
                throw new KeyNotFoundException("Aufgabe nicht gefunden.");
            }

            var trigger = reminder is null ? null : ToTrigger(reminder, task);
            var all = await reminders.ListByTaskAsync(taskId, cancellationToken);
            var changed = Apply(all, taskId, trigger);
            if (changed.Count > 0)
            {
                await reminders.SaveAllAsync(changed, cancellationToken);
            }

            return true;
        }, cancellationToken);

    private static ReminderDto ToDto(ReminderTrigger trigger) => new(trigger.Date, trigger.Time, trigger.MinutesBefore);

    private static ReminderTrigger ToTrigger(ReminderDto reminder, TodoTask task)
    {
        if (reminder.MinutesBefore is { } minutes)
        {
            if (minutes is < 0 or > IReminderService.MaxMinutesBefore)
            {
                throw new ArgumentException("Der Abstand zur Faelligkeit ist ungueltig.", nameof(reminder));
            }

            return task.DueDate.Value is null
                ? throw new ArgumentException("Eine Erinnerung vor der Faelligkeit braucht einen Faelligkeitstag.", nameof(reminder))
                : ReminderTrigger.Before(minutes);
        }

        return reminder is { Date: { } date, Time: { } clock }
            ? ReminderTrigger.At(date, clock)
            : throw new ArgumentException("Eine feste Erinnerung braucht Tag und Uhrzeit.", nameof(reminder));
    }

    /// <summary>
    /// Die erste Erinnerung (nicht geloeschte zuerst) behaelt den Ausloeser, weitere aktive werden geloescht, damit hoechstens eine
    /// aktiv bleibt (bei <c>null</c> alle). Geloeschte stehen vor dem Speichern der ersten, sonst verletzt der eindeutige Index.
    /// </summary>
    private List<Reminder> Apply(IReadOnlyList<Reminder> all, Guid taskId, ReminderTrigger? trigger)
    {
        var now = time.GetUtcNow();
        var keep = trigger is null ? 0 : 1;
        var changed = all.Skip(keep).Where(reminder => !reminder.Deleted.Value).Select(reminder => reminder.MarkDeleted(now)).ToList();
        if (trigger is not null && Primary(all.Count > 0 ? all[0] : null, taskId, trigger, now) is { } primary)
        {
            changed.Add(primary);
        }

        return changed;
    }

    private Reminder? Primary(Reminder? existing, Guid taskId, ReminderTrigger trigger, DateTimeOffset now)
    {
        if (existing is null)
        {
            return Reminder.Create(taskId, trigger, time);
        }

        var unchanged = !existing.Deleted.Value && existing.Trigger.Value == trigger;
        return unchanged ? null : existing.Reschedule(trigger, now);
    }
}
