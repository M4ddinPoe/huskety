namespace Huskety.Server.Application.Ntfy;

/// <summary>Ergebnis der Testnachricht.</summary>
public enum NtfyTestOutcome
{
    Sent,

    /// <summary>Das Konto hat keine ntfy-Anbindung.</summary>
    NotFound,

    /// <summary>Weder eine eigene Adresse noch die Standardadresse des Servers ist gesetzt.</summary>
    NoServerUrl,

    Unreachable,

    Unauthorized,

    Blocked,
}
