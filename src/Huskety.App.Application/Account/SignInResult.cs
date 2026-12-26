namespace Huskety.App.Application.Account;

/// <summary>Ergebnis einer Anmeldung.</summary>
public enum SignInResult
{
    Success,

    /// <summary>Angemeldet, aber das Passwort ist ein Einmal-Passwort und muss zuerst geaendert werden.</summary>
    PasswordChangeRequired,

    InvalidAddress,

    /// <summary>HTTP an eine oeffentliche oder unbekannte Adresse.</summary>
    InsecureAddress,

    /// <summary>HTTP an eine private Adresse; die App muss den Nutzer ausdruecklich fragen.</summary>
    NeedsConfirmation,

    ServerUnreachable,

    /// <summary>Die App ist zu alt fuer den Server; es wird nichts abgeglichen.</summary>
    AppTooOld,

    InvalidCredentials,

    Locked,

    Failed,
}
