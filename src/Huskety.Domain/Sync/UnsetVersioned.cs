namespace Huskety.Domain.Sync;

/// <summary>Erzeugt <see cref="Versioned{T}"/> fuer Felder, die noch nie gesetzt wurden.</summary>
public static class UnsetVersioned
{
    /// <summary>Ein Feld ohne Aenderung (Beginn der Zeitrechnung, ohne Geraet): jede echte Aenderung ist neuer.</summary>
    public static Versioned<T> Of<T>(T value) => new(value, DateTimeOffset.UnixEpoch, string.Empty);
}
