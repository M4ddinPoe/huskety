namespace Huskety.App.Application.Ai;

/// <summary>Welcher KI-Zugang fuer das Konto gilt, abgeleitet aus <c>source</c> des Servers.</summary>
public enum AiSource
{
    /// <summary>Kein Zugang, Scannen ist nicht moeglich.</summary>
    None,

    /// <summary>Der Zugang, den der Admin fuer alle hinterlegt hat.</summary>
    Admin,

    /// <summary>Der eigene Zugang des Kontos.</summary>
    Own,
}
