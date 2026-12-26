namespace Huskety.Server.Application.Auth;

/// <summary>Ein angemeldetes Geraet eines Kontos.</summary>
/// <param name="Id">ID der Sitzung.</param>
/// <param name="DeviceName">Name des Geraets.</param>
/// <param name="CreatedAt">Zeitpunkt der Anmeldung.</param>
/// <param name="LastUsedAt">Letzte Nutzung.</param>
/// <param name="Current">Die Sitzung, mit der abgefragt wurde.</param>
public sealed record SessionSummary(Guid Id, string DeviceName, DateTimeOffset CreatedAt, DateTimeOffset LastUsedAt, bool Current);
