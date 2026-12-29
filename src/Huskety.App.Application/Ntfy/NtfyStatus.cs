namespace Huskety.App.Application.Ntfy;

/// <summary>Ergebnis einer Aktion im Bereich "Benachrichtigungen", abgeleitet aus dem Problem-Type des Servers.</summary>
public enum NtfyStatus
{
    Success,

    /// <summary>Fuer das Konto ist keine ntfy-Anbindung gespeichert.</summary>
    NotConfigured,

    /// <summary>Kein Konto angemeldet oder der Huskety-Server ist nicht erreichbar.</summary>
    Offline,

    /// <summary>Das Token des Kontos wurde abgelehnt; neue Anmeldung noetig.</summary>
    SessionExpired,

    InvalidServerUrl,

    /// <summary>Keine eigene Adresse und der Huskety-Server hat keine Standardadresse fuer ntfy.</summary>
    ServerUrlRequired,

    InvalidTopic,

    InvalidToken,

    /// <summary>Problem-Type <c>outbound-blocked</c>: die ntfy-Adresse ist intern und nicht freigegeben.</summary>
    Blocked,

    /// <summary>Problem-Type <c>ntfy-unauthorized</c>: ntfy hat Token oder Topic abgelehnt.</summary>
    Unauthorized,

    /// <summary>Problem-Type <c>ntfy-unreachable</c>: ntfy war nicht erreichbar oder hat die Nachricht nicht angenommen.</summary>
    Unreachable,

    Failed,
}
