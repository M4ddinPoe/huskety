namespace Huskety.Server.Application.Ai;

/// <summary>Ergebnis einer Anfrage an den KI-Anbieter.</summary>
public enum AiCheckResult
{
    Succeeded,

    /// <summary>Der Anbieter hat mit 401 oder 403 geantwortet.</summary>
    Unauthorized,

    /// <summary>Keine Verbindung, Zeitueberschreitung oder eine andere Fehlerantwort.</summary>
    Unreachable,

    /// <summary>Das Ziel ist eine gesperrte, interne Adresse.</summary>
    Blocked,

    /// <summary>Der gespeicherte Schluessel laesst sich nicht mehr entschluesseln (Data-Protection-Schluessel verloren).</summary>
    KeyUnreadable,
}
