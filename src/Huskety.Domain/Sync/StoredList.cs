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

    public Versioned<bool> Deleted { get; private set; }

    public DateTimeOffset UpdatedAt => new[]
    {
        CreatedAt, Name.ChangedAt, FolderId.ChangedAt, Color.ChangedAt, Icon.ChangedAt, SortOrder.ChangedAt, Deleted.ChangedAt,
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
        Deleted = new(false, now, device),
    };

    public void Rename(string name, DateTimeOffset now, string device) => Name = Name.Set(name, now, device);

    public void MoveToFolder(Guid? folderId, DateTimeOffset now, string device) => FolderId = FolderId.Set(folderId, now, device);

    public void SetColor(string? color, DateTimeOffset now, string device) => Color = Color.Set(color, now, device);

    public void SetIcon(string? icon, DateTimeOffset now, string device) => Icon = Icon.Set(icon, now, device);

    public void MoveTo(long sortOrder, DateTimeOffset now, string device) => SortOrder = SortOrder.Set(sortOrder, now, device);

    public void MarkDeleted(DateTimeOffset now, string device) => Deleted = Deleted.Set(true, now, device);

    public void Restore(DateTimeOffset now, string device) => Deleted = Deleted.Set(false, now, device);
}
