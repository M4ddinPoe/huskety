namespace Huskety.Contracts;

/// <summary>Antwort der Anmeldung. Das Token wird nur hier einmal im Klartext ausgeliefert.</summary>
/// <param name="Token">Opakes Bearer-Token fuer den Header Authorization.</param>
/// <param name="ExpiresAt">Ablaufzeitpunkt in UTC. Verlaengert sich bei jeder Nutzung.</param>
public sealed record LoginResponse(string Token, DateTimeOffset ExpiresAt);
