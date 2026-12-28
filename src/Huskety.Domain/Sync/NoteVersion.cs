namespace Huskety.Domain.Sync;

/// <summary>
/// Eine aufgehobene Fassung der Notiz einer Aufgabe: die unterlegene beim Zusammenfuehren oder die ueberschriebene eines
/// anderen Geraets. Sie bleibt 30 Tage erhalten und laesst sich wiederherstellen.
/// </summary>
public sealed class NoteVersion
{
    /// <summary>Hoechstens so viele Fassungen je Aufgabe, die aelteste faellt weg.</summary>
    public const int MaxPerTask = 10;

    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    private NoteVersion()
    {
    }

    public Guid Id { get; private set; }

    public Guid TaskId { get; private set; }

    public Guid OwnerId { get; private set; }

    public string Text { get; private set; } = string.Empty;

    /// <summary>Wann diese Fassung geschrieben wurde (Zeitstempel des Feldes).</summary>
    public DateTimeOffset ChangedAt { get; private set; }

    /// <summary>Geraet oder Sitzung, das sie geschrieben hat.</summary>
    public string Device { get; private set; } = string.Empty;

    /// <summary>Wann der Server sie aufgehoben hat. Ab hier laufen die 30 Tage.</summary>
    public DateTimeOffset KeptAt { get; private set; }

    public DateTimeOffset ExpiresAt => KeptAt + Retention;

    public static NoteVersion Create(
        Guid id, StoredTask task, string text, DateTimeOffset changedAt, string device, DateTimeOffset keptAt) => new()
        {
            Id = id,
            TaskId = task.Id,
            OwnerId = task.OwnerId,
            Text = text,
            ChangedAt = changedAt,
            Device = device,
            KeptAt = keptAt,
        };
}
