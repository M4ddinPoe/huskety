namespace Huskety.Contracts;

/// <summary>Antwort von GET /api/v1/info. Braucht keine Anmeldung und enthaelt keine Nutzerdaten.</summary>
/// <param name="ServerVersion">Version des Servers (Major.Minor.Patch).</param>
/// <param name="MinAppVersion">Kleinste App-Version, die dieser Server unterstuetzt.</param>
/// <param name="ApiVersion">Hauptversion der API, z. B. 1.</param>
public sealed record InfoResponse(string ServerVersion, string MinAppVersion, int ApiVersion);
