namespace Huskety.Contracts;

/// <summary>Anfrage der Anmeldung (POST /api/v1/auth/login).</summary>
/// <param name="UserName">Benutzername, Gross- und Kleinschreibung egal.</param>
/// <param name="Password">Passwort des Kontos.</param>
public sealed record LoginRequest(string UserName, string Password);
