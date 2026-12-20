namespace Huskety.Domain.Todos;

/// <summary>Eine Aufgabenliste. Jedes syncbare Feld traegt seinen eigenen Aenderungszeitpunkt.</summary>
public sealed record TodoList(
    Guid Id,
    DateTimeOffset CreatedAt,
    Stamped<string> Title,
    Stamped<long> SortOrder,
    Stamped<bool> Deleted,
    Stamped<string> Color,
    Stamped<string> Icon)
{
    /// <summary>Farbe (Hex, z. B. <c>#2E9E6A</c>) fuer Listen, die noch keine eigene haben.</summary>
    public const string DefaultColor = "#7F91A5";

    /// <summary>Symbolname (Lucide) fuer Listen, die noch kein eigenes haben.</summary>
    public const string DefaultIcon = "List";

    public static TodoList Create(string title, long sortOrder, string color, string icon, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(
            EntityId.New(time), now, new(title, now), new(sortOrder, now), new(false, now), new(color, now), new(icon, now));
    }

    public static TodoList Create(string title, long sortOrder, TimeProvider time) =>
        Create(title, sortOrder, DefaultColor, DefaultIcon, time);

    public TodoList Rename(string title, DateTimeOffset now) => this with { Title = Title.Set(title, now) };

    public TodoList Recolor(string color, DateTimeOffset now) => this with { Color = Color.Set(color, now) };

    public TodoList ChangeIcon(string icon, DateTimeOffset now) => this with { Icon = Icon.Set(icon, now) };

    public TodoList MoveTo(long sortOrder, DateTimeOffset now) => this with { SortOrder = SortOrder.Set(sortOrder, now) };

    public TodoList MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };
}
