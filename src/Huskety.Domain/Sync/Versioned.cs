using Huskety.Domain.Todos;

namespace Huskety.Domain.Sync;

/// <summary>
/// Ein Feldwert auf dem Server mit Zeitpunkt und Kennung des Geraets (oder Zugriffs), das ihn zuletzt geaendert hat.
/// Die Kennung entscheidet bei gleichem Zeitstempel (die alphabetisch groessere gewinnt).
/// </summary>
public readonly record struct Versioned<T>(T Value, DateTimeOffset ChangedAt, string Device)
{
    /// <summary>Setzt einen geaenderten Wert. Der Zeitstempel ist streng monoton je Feld (siehe <see cref="StampClock"/>).</summary>
    public Versioned<T> Set(T value, DateTimeOffset now, string device) =>
        EqualityComparer<T>.Default.Equals(Value, value) ? this : new(value, StampClock.Next(now, ChangedAt), device);

    /// <summary>Uebernimmt die Aenderung nur, wenn sie neuer ist. Bei gleichem Zeitstempel gewinnt die groessere Geraete-ID.</summary>
    public Versioned<T> Merge(T value, DateTimeOffset at, string device)
    {
        var order = at.CompareTo(ChangedAt);
        var wins = order > 0 || (order == 0 && string.CompareOrdinal(device, Device) > 0);
        return wins ? new(value, at, device) : this;
    }
}
