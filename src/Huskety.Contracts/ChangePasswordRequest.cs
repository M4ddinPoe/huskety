namespace Huskety.Contracts;

/// <summary>Anfrage des Passwortwechsels (POST /api/v1/auth/change-password).</summary>
/// <param name="CurrentPassword">Bisheriges Passwort, auch das Einmal-Passwort.</param>
/// <param name="NewPassword">Neues Passwort, mindestens 10 Zeichen.</param>
public sealed record ChangePasswordRequest(string CurrentPassword, string NewPassword);
