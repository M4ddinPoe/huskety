namespace Huskety.App.Application.Abstractions;

/// <summary>Art eines fehlgeschlagenen Serveraufrufs, abgeleitet aus Status und Problem-<c>type</c>.</summary>
public enum ApiFailure
{
    None,
    Network,

    /// <summary>Das Zeitlimit des Clients lief ab; der Server kann die Anfrage trotzdem schon verarbeitet haben.</summary>
    Timeout,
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

    /// <summary>Der Admin hat eigene KI-Zugaenge abgeschaltet.</summary>
    OwnAiDisabled,

    /// <summary>Der KI-Anbieter hat den Schluessel abgelehnt.</summary>
    AiUnauthorized,

    /// <summary>Der KI-Anbieter war nicht erreichbar oder hat nicht wie erwartet geantwortet.</summary>
    AiUnreachable,

    /// <summary>Fuer das Konto gilt kein KI-Anbieter (Problem-Type <c>ai-not-configured</c>).</summary>
    AiNotConfigured,

    /// <summary>Das Bild fuer den Scan ist groesser als 5 MB (Problem-Type <c>image-too-large</c>).</summary>
    ImageTooLarge,

    /// <summary>Das Bild fuer den Scan ist weder JPEG noch PNG (Problem-Type <c>unsupported-image</c>).</summary>
    UnsupportedImage,

    /// <summary>Zu viele Scans in der letzten Stunde (Problem-Type <c>scan-limit</c>).</summary>
    ScanLimit,

    /// <summary>Die Importdatei ist kein gueltiger Export (Problem-Type <c>import-invalid</c>).</summary>
    ImportInvalid,

    /// <summary>Die Importdatei hat eine unbekannte <c>formatVersion</c> (Problem-Type <c>import-version</c>).</summary>
    ImportVersion,

    /// <summary>Die Importdatei ist groesser als 20 MB (Problem-Type <c>import-too-large</c> oder 413).</summary>
    ImportTooLarge,
    Other,
}
