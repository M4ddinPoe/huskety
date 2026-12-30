namespace Huskety.Contracts;

/// <summary>Werte von <see cref="AccountAiResponse.Source"/>: welcher KI-Zugang fuer ein Konto gilt.</summary>
public static class AiSources
{
    /// <summary>Der eigene Zugang des Kontos.</summary>
    public const string Own = "own";

    /// <summary>Der Zugang, den der Admin fuer alle hinterlegt hat.</summary>
    public const string Admin = "admin";

    /// <summary>Kein Zugang, Scannen ist nicht moeglich.</summary>
    public const string None = "none";
}
