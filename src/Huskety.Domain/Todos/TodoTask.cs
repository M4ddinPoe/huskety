namespace Huskety.Domain.Todos;

/// <summary>Eine Aufgabe. Wiederholung ist im Modell vorgesehen, wird aber noch nicht ausgewertet.</summary>
public sealed record TodoTask(
    Guid Id,
    DateTimeOffset CreatedAt,
    Stamped<Guid> ListId,
    Stamped<string> Title,
    Stamped<DateTimeOffset?> DueAt,
    Stamped<bool> Completed,
    Stamped<Recurrence> Repeat,
    Stamped<long> SortOrder,
    Stamped<bool> Deleted)
{
    public static TodoTask Create(Guid listId, string title, long sortOrder, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(
            EntityId.New(time),
            now,
            new(listId, now),
            new(title, now),
            new(null, now),
            new(false, now),
            new(Recurrence.None, now),
            new(sortOrder, now),
            new(false, now));
    }

    public TodoTask Rename(string title, DateTimeOffset now) => this with { Title = Title.Set(title, now) };

    public TodoTask SetDueAt(DateTimeOffset? dueAt, DateTimeOffset now) => this with { DueAt = DueAt.Set(dueAt, now) };

    public TodoTask SetCompleted(bool completed, DateTimeOffset now) => this with { Completed = Completed.Set(completed, now) };

    public TodoTask SetRepeat(Recurrence repeat, DateTimeOffset now) => this with { Repeat = Repeat.Set(repeat, now) };

    /// <summary>Verschiebt die Aufgabe in eine andere Liste, an die Stelle <paramref name="sortOrder"/> (z. B. ans Ende).</summary>
    public TodoTask MoveToList(Guid listId, long sortOrder, DateTimeOffset now) =>
        this with { ListId = ListId.Set(listId, now), SortOrder = SortOrder.Set(sortOrder, now) };

    public TodoTask MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };

    public TodoTask Restore(DateTimeOffset now) => this with { Deleted = Deleted.Set(false, now) };
}
