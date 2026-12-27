namespace Huskety.Domain.Sync;

/// <summary>
/// Ein Feldwert auf dem Server mit Zeitpunkt und Kennung des Geraets (oder Zugriffs), das ihn zuletzt geaendert hat.
/// Die Kennung entscheidet bei gleichem Zeitstempel (die alphabetisch groessere gewinnt).
/// </summary>
public readonly record struct Versioned<T>(T Value, DateTimeOffset ChangedAt, string Device)
{
    public Versioned<T> Set(T value, DateTimeOffset now, string device) =>
        EqualityComparer<T>.Default.Equals(Value, value) ? this : new(value, now, device);
}
