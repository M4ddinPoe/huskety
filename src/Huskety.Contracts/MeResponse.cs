namespace Huskety.Contracts;

/// <summary>Angemeldetes Konto (GET /api/v1/auth/me).</summary>
/// <param name="UserName">Benutzername wie angelegt.</param>
/// <param name="IsAdmin">Das Konto hat die Rolle Admin.</param>
public sealed record MeResponse(string UserName, bool IsAdmin);
