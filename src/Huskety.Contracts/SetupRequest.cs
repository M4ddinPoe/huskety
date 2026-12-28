namespace Huskety.Contracts;

/// <summary>Anfrage der Ersteinrichtung (POST /api/v1/setup).</summary>
/// <param name="Code">Einrichtungscode aus der Datei, die der Server beim Start nennt, mit oder ohne Bindestriche.</param>
/// <param name="UserName">Benutzername des Admin-Kontos.</param>
/// <param name="Password">Passwort, mindestens 10 Zeichen.</param>
public sealed record SetupRequest(string Code, string UserName, string Password);
