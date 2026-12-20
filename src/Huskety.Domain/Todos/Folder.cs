namespace Huskety.Domain.Todos;

/// <summary>Ein Ordner buendelt Listen (nur eine Ebene). Jedes syncbare Feld traegt seinen eigenen Aenderungszeitpunkt.</summary>
public sealed record Folder(
    Guid Id,
    DateTimeOffset CreatedAt,
    Stamped<string> Title,
    Stamped<long> SortOrder,
    Stamped<bool> Collapsed,
    Stamped<bool> Deleted)
{
    public static Folder Create(string title, long sortOrder, TimeProvider time)
    {
        var now = time.GetUtcNow();
        return new(EntityId.New(time), now, new(title, now), new(sortOrder, now), new(false, now), new(false, now));
    }

    public Folder Rename(string title, DateTimeOffset now) => this with { Title = Title.Set(title, now) };

    public Folder MoveTo(long sortOrder, DateTimeOffset now) => this with { SortOrder = SortOrder.Set(sortOrder, now) };

    public Folder SetCollapsed(bool collapsed, DateTimeOffset now) => this with { Collapsed = Collapsed.Set(collapsed, now) };

    public Folder MarkDeleted(DateTimeOffset now) => this with { Deleted = Deleted.Set(true, now) };
}
