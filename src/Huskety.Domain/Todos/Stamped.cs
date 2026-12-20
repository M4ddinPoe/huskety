namespace Huskety.Domain.Todos;

/// <summary>Ein Feldwert mit dem Zeitpunkt seiner letzten Aenderung (Grundlage fuer "letzter Schreiber gewinnt" je Feld).</summary>
public readonly record struct Stamped<T>(T Value, DateTimeOffset UpdatedAt)
{
    /// <summary>Setzt einen neuen Wert und stempelt ihn mit <paramref name="now"/>.</summary>
    public Stamped<T> Set(T value, DateTimeOffset now) => new(value, now);
}
