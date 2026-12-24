namespace Huskety.Server.Application.Auth;

/// <summary>Ergebnis einer erfolgreichen Anmeldung. Das Token existiert nur hier im Klartext.</summary>
/// <param name="Token">Opakes Bearer-Token.</param>
/// <param name="ExpiresAt">Ablaufzeitpunkt in UTC.</param>
public sealed record LoginResult(string Token, DateTimeOffset ExpiresAt);
