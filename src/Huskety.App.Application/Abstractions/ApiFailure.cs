namespace Huskety.App.Application.Abstractions;

/// <summary>Art eines fehlgeschlagenen Serveraufrufs, abgeleitet aus Status und Problem-<c>type</c>.</summary>
public enum ApiFailure
{
    None,
    Network,
    Unauthorized,
    InvalidCredentials,
    Locked,
    Validation,
    NotFound,

    /// <summary>Der Server verlangt zuerst einen Passwortwechsel (403 mit eigenem Problem-<c>type</c>).</summary>
    PasswordChangeRequired,

    /// <summary>Der Server durfte das Ziel eines ausgehenden Aufrufs (ntfy) nicht erreichen, weil es intern ist.</summary>
    OutboundBlocked,

    /// <summary>Der ntfy-Server hat das Token oder den Zugriff auf das Topic abgelehnt.</summary>
    NtfyUnauthorized,

    /// <summary>Der ntfy-Server war nicht erreichbar oder hat die Nachricht nicht angenommen.</summary>
    NtfyUnreachable,
    Other,
}
