namespace Huskety.Domain.Sync;

/// <summary>Erlaubte Werte des Listenfelds <c>sortMode</c>.</summary>
public static class SortModes
{
    public const string Manual = "manual";
    public const string Due = "due";

    public static bool IsKnown(string? value) => value is Manual or Due;
}
