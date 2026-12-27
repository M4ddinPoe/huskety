namespace Huskety.Domain.Sync;

/// <summary>
/// Merkt sich, dass ein Eintrag endgueltig entfernt wurde, damit andere Geraete ihn beim Abgleich ebenfalls entfernen
/// und spaetere Aenderungen fuer diese Id ignoriert werden. Bleibt 90 Tage erhalten.
/// </summary>
public sealed class Tombstone
{
    private Tombstone()
    {
    }

    public Guid Id { get; private set; }

    public Guid OwnerId { get; private set; }

    /// <summary>Art des Eintrags: <c>folder</c>, <c>list</c> oder <c>task</c>.</summary>
    public string Kind { get; private set; } = string.Empty;

    public DateTimeOffset RemovedAt { get; private set; }

    public static Tombstone Create(Guid id, Guid ownerId, string kind, DateTimeOffset removedAt) => new()
    {
        Id = id,
        OwnerId = ownerId,
        Kind = kind,
        RemovedAt = removedAt,
    };
}
