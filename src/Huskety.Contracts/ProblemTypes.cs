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
}
