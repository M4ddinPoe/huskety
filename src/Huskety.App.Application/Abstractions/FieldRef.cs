namespace Huskety.App.Application.Abstractions;

/// <summary>Verweis auf ein Feld eines Eintrags (<paramref name="Kind"/> und <paramref name="Field"/> wie im Abgleich der API).</summary>
public sealed record FieldRef(string Kind, Guid Id, string Field)
{
    /// <summary>Steht fuer alle Felder eines Eintrags, etwa nach einem abgelehnten Endgueltig-Loeschen.</summary>
    public const string AllFields = "*";
}
