namespace Huskety.Domain.Todos;

/// <summary>Eine Aufgabenliste. Jedes syncbare Feld traegt seinen eigenen Aenderungszeitpunkt.</summary>
public sealed record TodoList(
    Guid Id,
    DateTimeOffset CreatedAt,
    Stamped<string> Title,
    Stamped<long> SortOrder,
    Stamped<bool> Deleted)
{
    public static TodoList Create(string title, long sortOrder, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(EntityId.New(time), now, new(title, now), new(sortOrder, now), new(false, now));
    }

    public TodoList Rename(string title, DateTimeOffset now) => this with { Title = Title.Set(title, now) };

    public TodoList MoveTo(long sortOrder, DateTimeOffset now) => this with { SortOrder = SortOrder.Set(sortOrder, now) };

    public TodoList MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };
}
