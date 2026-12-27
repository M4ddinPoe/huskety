namespace Huskety.Domain.Sync;

/// <summary>Eine Aufgabe auf dem Server. Ohne Liste (<c>ListId</c> leer) liegt sie im Eingang.</summary>
public sealed class StoredTask : IOwnedRecord
{
    private StoredTask()
    {
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Versioned<Guid?> ListId { get; private set; }

    public Versioned<string> Title { get; private set; }

    public Versioned<string?> Note { get; private set; }

    public Versioned<DateOnly?> DueDate { get; private set; }

    public Versioned<TimeOnly?> DueTime { get; private set; }

    /// <summary>Lokale Wanduhrzeit ohne Zeitzone.</summary>
    public Versioned<DateTime?> ReminderAt { get; private set; }

    public Versioned<bool> Completed { get; private set; }

    public Versioned<long> SortOrder { get; private set; }

    public Versioned<bool> Deleted { get; private set; }

    public DateTimeOffset UpdatedAt => new[]
    {
        CreatedAt, ListId.ChangedAt, Title.ChangedAt, Note.ChangedAt, DueDate.ChangedAt, DueTime.ChangedAt,
        ReminderAt.ChangedAt, Completed.ChangedAt, SortOrder.ChangedAt, Deleted.ChangedAt,
    }.Max();

    public static StoredTask Create(Guid id, Guid ownerId, string title, DateTimeOffset now, string device) => new()
    {
        Id = id,
        OwnerId = ownerId,
        CreatedAt = now,
        ListId = new(null, now, device),
        Title = new(title, now, device),
        Note = new(null, now, device),
        DueDate = new(null, now, device),
        DueTime = new(null, now, device),
        ReminderAt = new(null, now, device),
        Completed = new(false, now, device),
        SortOrder = new(0, now, device),
        Deleted = new(false, now, device),
    };

    public void Rename(string title, DateTimeOffset now, string device) => Title = Title.Set(title, now, device);

    public void SetNote(string? note, DateTimeOffset now, string device) => Note = Note.Set(note, now, device);

    public void MoveToList(Guid? listId, DateTimeOffset now, string device) => ListId = ListId.Set(listId, now, device);

    public void SetDueDate(DateOnly? date, DateTimeOffset now, string device) => DueDate = DueDate.Set(date, now, device);

    public void SetDueTime(TimeOnly? time, DateTimeOffset now, string device) => DueTime = DueTime.Set(time, now, device);

    public void SetReminder(DateTime? reminderAt, DateTimeOffset now, string device) =>
        ReminderAt = ReminderAt.Set(reminderAt, now, device);

    public void SetCompleted(bool completed, DateTimeOffset now, string device) =>
        Completed = Completed.Set(completed, now, device);

    public void MoveTo(long sortOrder, DateTimeOffset now, string device) => SortOrder = SortOrder.Set(sortOrder, now, device);

    public void MarkDeleted(DateTimeOffset now, string device) => Deleted = Deleted.Set(true, now, device);

    public void Restore(DateTimeOffset now, string device) => Deleted = Deleted.Set(false, now, device);
}
