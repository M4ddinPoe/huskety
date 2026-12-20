namespace Huskety.Domain.Todos;

/// <summary>Eine Erinnerung zu einer Aufgabe.</summary>
public sealed record Reminder(
    Guid Id,
    DateTimeOffset CreatedAt,
    Guid TaskId,
    Stamped<DateTimeOffset> RemindAt,
    Stamped<bool> Deleted)
{
    public static Reminder Create(Guid taskId, DateTimeOffset remindAt, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(EntityId.New(time), now, taskId, new(remindAt, now), new(false, now));
    }

    public Reminder Reschedule(DateTimeOffset remindAt, DateTimeOffset now) => this with { RemindAt = RemindAt.Set(remindAt, now) };

    public Reminder MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };
}
