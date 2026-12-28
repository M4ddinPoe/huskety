namespace Huskety.Domain.Sync;

/// <summary>Eine Aufgabe auf dem Server. Ohne Liste (<c>ListId</c> leer) liegt sie im Eingang.</summary>
public sealed class StoredTask : IOwnedRecord
{
    /// <summary>Kennung des Servers als Geraet der Felder, die nur er setzt (<see cref="NoteVersionCount"/>).</summary>
    public const string ServerDevice = "server";

    private readonly List<NoteVersion> _keptVersions = [];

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

    /// <summary>Zahl der aufgehobenen Notizfassungen. Nur der Server setzt das Feld, es gehoert nicht zu <see cref="UpdatedAt"/>.</summary>
    public Versioned<long> NoteVersionCount { get; private set; }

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
        NoteVersionCount = UnsetVersioned.Of(0L),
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
        NoteVersionCount = UnsetVersioned.Of(0L),
    };

    public void MergeList(Guid? listId, DateTimeOffset at, string device) => ListId = ListId.Merge(listId, at, device);

    public void MergeTitle(string title, DateTimeOffset at, string device) => Title = Title.Merge(title, at, device);

    /// <summary>
    /// Fuehrt eine Notiz aus dem Abgleich zusammen. Die Fassung, die dabei verliert, wird aufgehoben: die bisherige, wenn ein
    /// anderes Geraet sie ueberschreibt, sonst die eingehende, wenn sie aelter ist. <paramref name="now"/> ist die Zeit des Servers.
    /// </summary>
    public void MergeNote(string? note, DateTimeOffset at, string device, DateTimeOffset now)
    {
        var before = Note;
        Note = before.Merge(note, at, device);
        if (Equals(before.Value, note))
        {
            return;
        }

        if (Note != before)
        {
            KeepOverwritten(before, device, now);
        }
        else
        {
            Keep(note, at, device, now);
        }
    }

    public void MergeDueDate(DateOnly? date, DateTimeOffset at, string device) => DueDate = DueDate.Merge(date, at, device);

    public void MergeDueTime(TimeOnly? time, DateTimeOffset at, string device) => DueTime = DueTime.Merge(time, at, device);

    public void MergeReminder(DateTime? reminderAt, DateTimeOffset at, string device) =>
        ReminderAt = ReminderAt.Merge(reminderAt, at, device);

    public void MergeCompleted(bool completed, DateTimeOffset at, string device) => Completed = Completed.Merge(completed, at, device);

    public void MergeSortOrder(long sortOrder, DateTimeOffset at, string device) => SortOrder = SortOrder.Merge(sortOrder, at, device);

    public void MergeDeleted(bool deleted, DateTimeOffset at, string device) => Deleted = Deleted.Merge(deleted, at, device);

    public void Rename(string title, DateTimeOffset now, string device) => Title = Title.Set(title, now, device);

    /// <summary>Setzt die Notiz (REST). Ueberschreibt ein anderes Geraet die Notiz, wird die bisherige Fassung aufgehoben.</summary>
    public void SetNote(string? note, DateTimeOffset now, string device)
    {
        var before = Note;
        Note = before.Set(note, now, device);
        if (Note != before)
        {
            KeepOverwritten(before, device, now);
        }
    }

    /// <summary>
    /// Stellt eine aufgehobene Fassung als neue Aenderung her. Die bisherige Notiz wird selbst aufgehoben, die
    /// wiederhergestellte Fassung ist danach keine mehr (der Aufrufer entfernt sie).
    /// </summary>
    public void RestoreNote(NoteVersion version, DateTimeOffset now, string device)
    {
        var before = Note;
        Note = before.Set(version.Text, now, device);
        SetNoteVersionCount(Math.Max(NoteVersionCount.Value - 1, 0), now);
        if (!Equals(before.Value, version.Text))
        {
            Keep(before.Value, before.ChangedAt, before.Device, now);
        }
    }

    /// <summary>Setzt die Zahl der aufgehobenen Fassungen (etwa nach dem Ablauf). Nur der Server ruft das auf.</summary>
    public void SetNoteVersionCount(long count, DateTimeOffset now) =>
        NoteVersionCount = NoteVersionCount.Set(count, now, ServerDevice);

    /// <summary>Gibt die seit dem letzten Aufruf aufzuhebenden Fassungen heraus. Der Speicher legt sie beim Speichern an.</summary>
    public IReadOnlyList<NoteVersion> TakeKeptVersions()
    {
        var kept = _keptVersions.ToArray();
        _keptVersions.Clear();
        return kept;
    }

    private void KeepOverwritten(Versioned<string?> before, string device, DateTimeOffset now)
    {
        if (before.ChangedAt > DateTimeOffset.MinValue && before.Device != device)
        {
            Keep(before.Value, before.ChangedAt, before.Device, now);
        }
    }

    private void Keep(string? text, DateTimeOffset changedAt, string device, DateTimeOffset now)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        _keptVersions.Add(NoteVersion.Create(Guid.CreateVersion7(now), this, text, changedAt, device, now));
        SetNoteVersionCount(Math.Min(NoteVersionCount.Value + 1, NoteVersion.MaxPerTask), now);
    }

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
