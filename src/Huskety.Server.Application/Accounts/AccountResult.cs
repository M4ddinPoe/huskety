namespace Huskety.Server.Application.Accounts;

/// <summary>Ergebnis einer Verwaltungsaktion. Das Einmal-Passwort steht nur hier, nur bei Anlegen und Zuruecksetzen.</summary>
/// <param name="Outcome">Ausgang der Aktion.</param>
/// <param name="OneTimePassword">Klartext des Einmal-Passworts. Wird nicht gespeichert und nicht geloggt.</param>
public sealed record AccountResult(AccountOutcome Outcome, string? OneTimePassword = null);
