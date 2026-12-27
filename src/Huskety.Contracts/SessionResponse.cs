namespace Huskety.Contracts;

/// <summary>Eine angemeldete Sitzung (Geraet) in GET /api/v1/auth/sessions.</summary>
/// <param name="Id">ID der Sitzung, nicht das Token.</param>
/// <param name="DeviceName">Name des Geraets, bei der Anmeldung vergeben.</param>
/// <param name="CreatedAt">Zeitpunkt der Anmeldung in UTC.</param>
/// <param name="LastUsedAt">Letzte Nutzung in UTC.</param>
/// <param name="Current"><c>true</c> fuer die Sitzung, mit der die Liste abgerufen wurde.</param>
public sealed record SessionResponse(Guid Id, string DeviceName, DateTimeOffset CreatedAt, DateTimeOffset LastUsedAt, bool Current);
