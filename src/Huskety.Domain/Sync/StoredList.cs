namespace Huskety.Domain.Sync;

/// <summary>Eine Liste auf dem Server. Jedes Feld traegt Zeitpunkt und Geraet seiner letzten Aenderung.</summary>
public sealed class StoredList : IOwnedRecord
{
    private StoredList()
    {
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Versioned<string> Name { get; private set; }

    public Versioned<Guid?> FolderId { get; private set; }

    /// <summary>Farbschluessel, z. B. <c>green</c>. Unbekannte Werte bleiben erhalten.</summary>
    public Versioned<string?> Color { get; private set; }

    /// <summary>Lucide-Name, z. B. <c>shopping-cart</c>. Unbekannte Werte bleiben erhalten.</summary>
    public Versioned<string?> Icon { get; private set; }

    public Versioned<long> SortOrder { get; private set; }

    /// <summary>Sortierung der Aufgaben: <see cref="SortModes.Manual"/> oder <see cref="SortModes.Due"/>.</summary>
    public Versioned<string> SortMode { get; private set; }

    public Versioned<bool> Deleted { get; private set; }

    public DateTimeOffset UpdatedAt => new[]
    {
        CreatedAt, Name.ChangedAt, FolderId.ChangedAt, Color.ChangedAt, Icon.ChangedAt, SortOrder.ChangedAt, SortMode.ChangedAt,
        Deleted.ChangedAt,
    }.Max();

    public static StoredList Create(Guid id, Guid ownerId, string name, DateTimeOffset now, string device) => new()
    {
        Id = id,
        OwnerId = ownerId,
        CreatedAt = now,
        Name = new(name, now, device),
        FolderId = new(null, now, device),
        Color = new(null, now, device),
        Icon = new(null, now, device),
        SortOrder = new(0, now, device),
        SortMode = new(SortModes.Manual, now, device),
        Deleted = new(false, now, device),
    };

    /// <summary>Ein Eintrag, der zuerst durch den Abgleich entsteht: alle Felder sind ungesetzt, jede Aenderung ist neuer.</summary>
    public static StoredList Placeholder(Guid id, Guid ownerId, DateTimeOffset createdAt) => new()
    {
        Id = id,
        OwnerId = ownerId,
        CreatedAt = createdAt,
        Name = UnsetVersioned.Of(string.Empty),
        FolderId = UnsetVersioned.Of<Guid?>(null),
        Color = UnsetVersioned.Of<string?>(null),
        Icon = UnsetVersioned.Of<string?>(null),
        SortOrder = UnsetVersioned.Of(0L),
        SortMode = UnsetVersioned.Of(SortModes.Manual),
        Deleted = UnsetVersioned.Of(false),
    };

    public void MergeName(string name, DateTimeOffset at, string device) => Name = Name.Merge(name, at, device);

    public void MergeFolder(Guid? folderId, DateTimeOffset at, string device) => FolderId = FolderId.Merge(folderId, at, device);

    public void MergeColor(string? color, DateTimeOffset at, string device) => Color = Color.Merge(color, at, device);

    public void MergeIcon(string? icon, DateTimeOffset at, string device) => Icon = Icon.Merge(icon, at, device);

    public void MergeSortOrder(long sortOrder, DateTimeOffset at, string device) => SortOrder = SortOrder.Merge(sortOrder, at, device);

    public void MergeSortMode(string sortMode, DateTimeOffset at, string device) => SortMode = SortMode.Merge(sortMode, at, device);

    public void MergeDeleted(bool deleted, DateTimeOffset at, string device) => Deleted = Deleted.Merge(deleted, at, device);

    public void SetSortMode(string sortMode, DateTimeOffset now, string device) => SortMode = SortMode.Set(sortMode, now, device);

    public void Rename(string name, DateTimeOffset now, string device) => Name = Name.Set(name, now, device);

    public void MoveToFolder(Guid? folderId, DateTimeOffset now, string device) => FolderId = FolderId.Set(folderId, now, device);

    public void SetColor(string? color, DateTimeOffset now, string device) => Color = Color.Set(color, now, device);

    public void SetIcon(string? icon, DateTimeOffset now, string device) => Icon = Icon.Set(icon, now, device);

    public void MoveTo(long sortOrder, DateTimeOffset now, string device) => SortOrder = SortOrder.Set(sortOrder, now, device);

    public void MarkDeleted(DateTimeOffset now, string device) => Deleted = Deleted.Set(true, now, device);

    public void Restore(DateTimeOffset now, string device) => Deleted = Deleted.Set(false, now, device);
}
