namespace Huskety.Domain.Sync;

/// <summary>Grenzwerte der Felder (siehe <c>docs/festlegungen.md</c>).</summary>
public static class FieldLimits
{
    public const int Name = 100;
    public const int Title = 500;
    public const int Note = 20_000;

    /// <summary>Farbschluessel und Lucide-Name einer Liste.</summary>
    public const int Key = 50;
}
