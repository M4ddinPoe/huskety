namespace Huskety.Server.Application.Scan;

/// <summary>Warum ein Scan keine Vorschlaege liefert. Der Endpunkt uebersetzt jeden Wert in einen Problem-Type.</summary>
public enum ScanFailure
{
    None,

    /// <summary>Groesser als <see cref="ScanImage.MaxBytes"/>.</summary>
    ImageTooLarge,

    /// <summary>Weder JPEG noch PNG oder leer.</summary>
    UnsupportedImage,

    /// <summary>Fuer das Konto gilt kein KI-Anbieter.</summary>
    AiNotConfigured,

    /// <summary>Die Scan-Grenze je Stunde ist erreicht.</summary>
    LimitReached,

    /// <summary>Der Anbieter liegt an einer gesperrten Adresse.</summary>
    OutboundBlocked,

    /// <summary>Der Anbieter hat den Schluessel abgelehnt.</summary>
    AiUnauthorized,

    /// <summary>Der Anbieter war nicht erreichbar oder hat mit einem Fehler geantwortet.</summary>
    AiUnreachable,
}
