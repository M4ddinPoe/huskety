namespace Huskety.App.Application.Ai;

/// <summary>Ergebnis einer Aktion im Bereich "KI", abgeleitet aus dem Problem-Type des Servers.</summary>
public enum AiStatus
{
    Success,

    /// <summary>Fuer das Konto gilt kein KI-Zugang, weder ein eigener noch einer vom Admin.</summary>
    NotConfigured,

    /// <summary>Kein Konto angemeldet oder der Huskety-Server ist nicht erreichbar.</summary>
    Offline,

    /// <summary>Das Token des Kontos wurde abgelehnt; neue Anmeldung noetig.</summary>
    SessionExpired,

    InvalidBaseUrl,

    InvalidModel,

    InvalidKey,

    /// <summary>Problem-Type <c>own-ai-disabled</c>: der Admin hat eigene KI-Zugaenge abgeschaltet.</summary>
    OwnDisabled,

    /// <summary>Problem-Type <c>outbound-blocked</c>: die Adresse des KI-Anbieters ist intern und nicht freigegeben.</summary>
    Blocked,

    /// <summary>Problem-Type <c>ai-unauthorized</c>: der KI-Anbieter hat den Schluessel abgelehnt.</summary>
    Unauthorized,

    /// <summary>Problem-Type <c>ai-unreachable</c>: der KI-Anbieter war nicht erreichbar oder hat mit einem Fehler geantwortet.</summary>
    Unreachable,

    Failed,
}
