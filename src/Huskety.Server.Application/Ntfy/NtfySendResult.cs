namespace Huskety.Server.Application.Ntfy;

/// <summary>Ergebnis eines Versands an ntfy.</summary>
public enum NtfySendResult
{
    Sent,

    /// <summary>Nicht erreichbar, Zeitlimit oder eine Antwort ausser 2xx, 401 und 403.</summary>
    Unreachable,

    /// <summary>ntfy antwortete mit 401 oder 403, oder das gespeicherte Token laesst sich nicht mehr entschluesseln.</summary>
    Unauthorized,

    /// <summary>Die Adresse ist gesperrt (interne Netze, siehe <c>OutboundBlockedException</c>).</summary>
    Blocked,
}
