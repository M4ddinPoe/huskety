namespace Huskety.App.Application.Scan;

/// <summary>Ergebnis eines Scans oder der Pruefung davor, abgeleitet aus dem Problem-Type des Servers (US-603a).</summary>
public enum ScanStatus
{
    Success,

    /// <summary>Kein Konto angemeldet (lokaler Modus) oder die Anmeldung ist abgelaufen.</summary>
    LocalMode,

    /// <summary>Der Huskety-Server ist nicht erreichbar.</summary>
    Offline,

    /// <summary>Das Token des Kontos wurde abgelehnt; neue Anmeldung noetig.</summary>
    SessionExpired,

    /// <summary>Kein KI-Zugang (<c>source: none</c> bzw. Problem-Type <c>ai-not-configured</c>).</summary>
    NotConfigured,

    /// <summary>Das Foto liess sich auf dem Geraet nicht lesen.</summary>
    ImageUnreadable,

    /// <summary>Das Bild ist zu gross (auf dem Geraet oder Problem-Type <c>image-too-large</c>).</summary>
    ImageTooLarge,

    /// <summary>Problem-Type <c>unsupported-image</c> oder ein fehlendes Bild (<c>validation</c>).</summary>
    UnsupportedImage,

    /// <summary>Problem-Type <c>scan-limit</c>: zu viele Scans in der letzten Stunde.</summary>
    LimitReached,

    /// <summary>Problem-Type <c>outbound-blocked</c>: die Adresse des KI-Anbieters ist intern und nicht freigegeben.</summary>
    Blocked,

    /// <summary>Problem-Type <c>ai-unauthorized</c>: der KI-Anbieter hat den Schluessel abgelehnt.</summary>
    AiUnauthorized,

    /// <summary>Problem-Type <c>ai-unreachable</c>: der KI-Anbieter war nicht erreichbar oder hat nicht passend geantwortet.</summary>
    AiUnreachable,

    Failed,
}
