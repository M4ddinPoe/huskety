namespace Huskety.Server.Application.Setup;

/// <summary>Neu erzeugter Einrichtungscode.</summary>
/// <param name="Code">Der Code als <c>XXXX-XXXX-XXXX</c>. Ein Geheimnis, wird nie geloggt.</param>
/// <param name="ExpiresAt">Ab diesem Zeitpunkt wird der Code wie ein falscher abgelehnt.</param>
public sealed record IssuedSetupCode(string Code, DateTimeOffset ExpiresAt);
