namespace Huskety.App.Application.Account;

/// <summary>Ergebnis einer Kontoaktion nach der Anmeldung (Passwort aendern, Geraet abmelden, Liste laden).</summary>
public enum AccountActionResult
{
    Success,

    /// <summary>Kein Konto angemeldet oder der Server ist nicht erreichbar.</summary>
    Offline,

    /// <summary>Das Token wurde abgelehnt; neue Anmeldung noetig.</summary>
    SessionExpired,

    /// <summary>Eingabe abgelehnt, etwa falsches bisheriges oder zu kurzes neues Passwort.</summary>
    Rejected,

    Locked,

    /// <summary>Der Server verlangt zuerst einen Passwortwechsel, bevor andere Aktionen moeglich sind.</summary>
    PasswordChangeRequired,

    Failed,
}
