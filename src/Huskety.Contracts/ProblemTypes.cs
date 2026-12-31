namespace Huskety.Contracts;

/// <summary>Stabile Problem-Typen (RFC 9457). Die App uebersetzt anhand des Typs, nie anhand des Textes.</summary>
public static class ProblemTypes
{
    public const string Validation = "https://huskety.app/problems/validation";

    public const string NotFound = "https://huskety.app/problems/not-found";

    public const string AlreadyExists = "https://huskety.app/problems/already-exists";

    public const string SetupCompleted = "https://huskety.app/problems/setup-completed";

    public const string SetupCodeInvalid = "https://huskety.app/problems/setup-code-invalid";

    public const string SetupCodeLocked = "https://huskety.app/problems/setup-code-locked";

    public const string InvalidCredentials = "https://huskety.app/problems/invalid-credentials";

    public const string LoginLocked = "https://huskety.app/problems/login-locked";

    public const string PasswordChangeRequired = "https://huskety.app/problems/password-change-required";

    /// <summary>Ein ausgehender Aufruf (KI, ntfy) zielte auf eine gesperrte, interne Adresse.</summary>
    public const string OutboundBlocked = "https://huskety.app/problems/outbound-blocked";

    /// <summary>Der ntfy-Server war nicht erreichbar oder hat die Nachricht nicht angenommen.</summary>
    public const string NtfyUnreachable = "https://huskety.app/problems/ntfy-unreachable";

    /// <summary>Der ntfy-Server hat das Token oder den Zugriff auf das Thema abgelehnt.</summary>
    public const string NtfyUnauthorized = "https://huskety.app/problems/ntfy-unauthorized";

    /// <summary>Der KI-Anbieter war nicht erreichbar, hat nicht rechtzeitig oder mit einem Fehler geantwortet.</summary>
    public const string AiUnreachable = "https://huskety.app/problems/ai-unreachable";

    /// <summary>Der KI-Anbieter hat den Schluessel abgelehnt (401 oder 403).</summary>
    public const string AiUnauthorized = "https://huskety.app/problems/ai-unauthorized";

    /// <summary>Der Admin hat eigene KI-Zugaenge abgeschaltet.</summary>
    public const string OwnAiDisabled = "https://huskety.app/problems/own-ai-disabled";

    /// <summary>Fuer das Konto gilt kein KI-Anbieter, weder ein eigener noch der des Admins.</summary>
    public const string AiNotConfigured = "https://huskety.app/problems/ai-not-configured";

    /// <summary>Das Bild fuer den Scan ist groesser als 5 MB.</summary>
    public const string ImageTooLarge = "https://huskety.app/problems/image-too-large";

    /// <summary>Das Bild fuer den Scan fehlt oder ist weder JPEG noch PNG.</summary>
    public const string UnsupportedImage = "https://huskety.app/problems/unsupported-image";

    /// <summary>Das Konto hat in der letzten Stunde schon die erlaubte Zahl an Scans genutzt.</summary>
    public const string ScanLimit = "https://huskety.app/problems/scan-limit";

    /// <summary>Die Importdatei ist kein gueltiger Export: kaputtes JSON, ein Pflichtfeld fehlt, ein Wert ist ungueltig.</summary>
    public const string ImportInvalid = "https://huskety.app/problems/import-invalid";

    /// <summary>Die Importdatei hat eine <c>formatVersion</c>, die der Server nicht kennt.</summary>
    public const string ImportVersion = "https://huskety.app/problems/import-version";

    /// <summary>Die Importdatei ist groesser als 20 MB.</summary>
    public const string ImportTooLarge = "https://huskety.app/problems/import-too-large";
}
