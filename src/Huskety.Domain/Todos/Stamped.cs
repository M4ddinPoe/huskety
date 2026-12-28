namespace Huskety.Domain.Todos;

/// <summary>
/// Ein Feldwert mit dem Zeitpunkt seiner letzten Aenderung und dem Geraet, das ihn geschrieben hat
/// (Grundlage fuer "letzter Schreiber gewinnt" je Feld; bei gleichem Zeitpunkt entscheidet die groessere Geraete-ID).
/// <see cref="Guid.Empty"/> als <paramref name="DeviceId"/> bedeutet: auf diesem Geraet geschrieben.
/// Die Abgleichschicht ersetzt es durch die echte Geraete-ID, die Domain kennt sie nicht.
/// </summary>
public readonly record struct Stamped<T>(T Value, DateTimeOffset UpdatedAt, Guid DeviceId = default)
{
    /// <summary>
    /// Setzt einen neuen Wert und stempelt ihn mit <paramref name="now"/> als Aenderung dieses Geraets.
    /// Liegt <paramref name="now"/> nicht nach dem bisherigen Zeitstempel, gilt dieser plus ein Schritt (<see cref="StampClock"/>).
    /// </summary>
    public Stamped<T> Set(T value, DateTimeOffset now) => new(value, StampClock.Next(now, UpdatedAt));
}
