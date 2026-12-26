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

    /// <summary>Ein Eintrag, der zuerst durch den Abgleich entsteht: alle Felder sind ungesetzt, jede Aenderung ist neuer.</summary>
    public static StoredTask Placeholder(Guid id, Guid ownerId, DateTimeOffset createdAt) => new()
    {
        Id = id,
        OwnerId = ownerId,
        CreatedAt = createdAt,
        ListId = UnsetVersioned.Of<Guid?>(null),
        Title = UnsetVersioned.Of(string.Empty),
        Note = UnsetVersioned.Of<string?>(null),
        DueDate = UnsetVersioned.Of<DateOnly?>(null),
        DueTime = UnsetVersioned.Of<TimeOnly?>(null),
        ReminderAt = UnsetVersioned.Of<DateTime?>(null),
        Completed = UnsetVersioned.Of(false),
        SortOrder = UnsetVersioned.Of(0L),
        Deleted = UnsetVersioned.Of(false),
    };

    public void MergeList(Guid? listId, DateTimeOffset at, string device) => ListId = ListId.Merge(listId, at, device);

    public void MergeTitle(string title, DateTimeOffset at, string device) => Title = Title.Merge(title, at, device);

    public void MergeNote(string? note, DateTimeOffset at, string device) => Note = Note.Merge(note, at, device);

    public void MergeDueDate(DateOnly? date, DateTimeOffset at, string device) => DueDate = DueDate.Merge(date, at, device);

    public void MergeDueTime(TimeOnly? time, DateTimeOffset at, string device) => DueTime = DueTime.Merge(time, at, device);

    public void MergeReminder(DateTime? reminderAt, DateTimeOffset at, string device) =>
        ReminderAt = ReminderAt.Merge(reminderAt, at, device);

    public void MergeCompleted(bool completed, DateTimeOffset at, string device) => Completed = Completed.Merge(completed, at, device);

    public void MergeSortOrder(long sortOrder, DateTimeOffset at, string device) => SortOrder = SortOrder.Merge(sortOrder, at, device);

    public void MergeDeleted(bool deleted, DateTimeOffset at, string device) => Deleted = Deleted.Merge(deleted, at, device);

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
