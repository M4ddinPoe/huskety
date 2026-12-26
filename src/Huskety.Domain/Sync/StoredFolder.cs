namespace Huskety.Domain.Sync;

/// <summary>Ein Ordner auf dem Server. Jedes Feld traegt Zeitpunkt und Geraet seiner letzten Aenderung.</summary>
public sealed class StoredFolder : IOwnedRecord
{
    private StoredFolder()
    {
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Versioned<string> Name { get; private set; }

    public Versioned<long> SortOrder { get; private set; }

    public Versioned<bool> Deleted { get; private set; }

    public DateTimeOffset UpdatedAt => new[] { CreatedAt, Name.ChangedAt, SortOrder.ChangedAt, Deleted.ChangedAt }.Max();

    public static StoredFolder Create(Guid id, Guid ownerId, string name, long sortOrder, DateTimeOffset now, string device) => new()
    {
        Id = id,
        OwnerId = ownerId,
        CreatedAt = now,
        Name = new(name, now, device),
        SortOrder = new(sortOrder, now, device),
        Deleted = new(false, now, device),
    };

    public void Rename(string name, DateTimeOffset now, string device) => Name = Name.Set(name, now, device);

    public void MoveTo(long sortOrder, DateTimeOffset now, string device) => SortOrder = SortOrder.Set(sortOrder, now, device);

    public void MarkDeleted(DateTimeOffset now, string device) => Deleted = Deleted.Set(true, now, device);

    public void Restore(DateTimeOffset now, string device) => Deleted = Deleted.Set(false, now, device);
}
