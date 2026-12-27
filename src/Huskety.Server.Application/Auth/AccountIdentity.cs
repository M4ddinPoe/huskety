namespace Huskety.Server.Application.Auth;

/// <summary>Angemeldetes Konto, wie es die Pruefung einer Sitzung oder eines Verwaltungs-Cookies liefert.</summary>
/// <param name="UserId">ID des Kontos.</param>
/// <param name="UserName">Benutzername wie angelegt.</param>
/// <param name="IsAdmin">Rolle Admin.</param>
/// <param name="MustChangePassword">Das Passwort muss zuerst geaendert werden.</param>
/// <param name="SecurityStamp">Aktueller Sicherheitsstempel des Kontos.</param>
/// <param name="SessionId">ID der Sitzung, nur bei API-Sitzungen.</param>
/// <param name="AccessTokenId">ID des persoenlichen Zugriffstokens, nur bei dessen Nutzung.</param>
/// <param name="CanWrite">Schreiben erlaubt; nur bei Tokens mit dem Recht "Lesen" <c>false</c>.</param>
public sealed record AccountIdentity(
    Guid UserId,
    string UserName,
    bool IsAdmin,
    bool MustChangePassword,
    string SecurityStamp,
    Guid? SessionId = null,
    Guid? AccessTokenId = null,
    bool CanWrite = true);
