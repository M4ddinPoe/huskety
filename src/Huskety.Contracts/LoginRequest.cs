namespace Huskety.Contracts;

/// <summary>Anfrage der Anmeldung (POST /api/v1/auth/login).</summary>
/// <param name="UserName">Benutzername, Gross- und Kleinschreibung egal.</param>
/// <param name="Password">Passwort des Kontos.</param>
/// <param name="DeviceName">Name des Geraets, hoechstens 100 Zeichen. Leer wird zu "Unbekanntes Geraet".</param>
public sealed record LoginRequest(string UserName, string Password, string? DeviceName = null);
