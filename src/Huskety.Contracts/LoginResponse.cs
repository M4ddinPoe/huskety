namespace Huskety.Contracts;

/// <summary>Antwort der Anmeldung. Das Token wird nur hier einmal im Klartext ausgeliefert.</summary>
/// <param name="Token">Opakes Bearer-Token fuer den Header Authorization.</param>
/// <param name="ExpiresAt">Ablaufzeitpunkt in UTC. Verlaengert sich bei jeder Nutzung.</param>
/// <param name="MustChangePassword">
/// Das Passwort ist ein Einmal-Passwort. Bis zum Wechsel ueber <see cref="ApiRoutes.ChangePassword"/>
/// antworten alle anderen Endpunkte mit 403 und <see cref="ProblemTypes.PasswordChangeRequired"/>.
/// </param>
public sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt, bool MustChangePassword = false);
