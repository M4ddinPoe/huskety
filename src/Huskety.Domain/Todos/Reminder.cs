namespace Huskety.Domain.Todos;

/// <summary>Eine Erinnerung zu einer Aufgabe. Pro Aufgabe gibt es hoechstens eine nicht geloeschte.</summary>
public sealed record Reminder(
    Guid Id,
    DateTimeOffset CreatedAt,
    Guid TaskId,
    Stamped<ReminderTrigger> Trigger,
    Stamped<bool> Deleted)
{
    public static Reminder Create(Guid taskId, ReminderTrigger trigger, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(EntityId.New(time), now, taskId, new(trigger, now), new(false, now));
    }

    /// <summary>Aendert den Ausloeser und stellt eine geloeschte Erinnerung wieder her.</summary>
    public Reminder Reschedule(ReminderTrigger trigger, DateTimeOffset now) =>
        this with
        {
            Trigger = Trigger.Value == trigger ? Trigger : Trigger.Set(trigger, now),
            Deleted = Deleted.Value ? Deleted.Set(false, now) : Deleted,
        };

    public Reminder MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };
}
