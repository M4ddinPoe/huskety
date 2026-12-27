namespace Huskety.Domain.Sync;

/// <summary>Erzeugt <see cref="Versioned{T}"/> fuer Felder, die noch nie gesetzt wurden.</summary>
public static class UnsetVersioned
{
    /// <summary>
    /// Ein Feld ohne Aenderung (kleinster Zeitpunkt, ohne Geraet): jede echte Aenderung ist neuer.
    /// Der Abgleich lehnt <c>default</c> (= <see cref="DateTimeOffset.MinValue"/>) als <c>changedAt</c> ab.
    /// </summary>
    public static Versioned<T> Of<T>(T value) => new(value, DateTimeOffset.MinValue, string.Empty);
}
