namespace Huskety.Contracts;

/// <summary>Antwort von GET /api/v1/setup/status. Braucht keine Anmeldung.</summary>
/// <param name="AdminRequired">True, solange noch kein Admin-Konto existiert.</param>
public sealed record SetupStatusResponse(bool AdminRequired);
