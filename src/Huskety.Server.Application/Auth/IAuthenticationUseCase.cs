namespace Huskety.Server.Application.Auth;

/// <summary>Prueft Sitzungstokens der API und die Anmeldung der Verwaltungsseite.</summary>
public interface IAuthenticationUseCase
{
    /// <summary>Liefert das Konto zu einem gueltigen Token und verlaengert die Sitzung. Sonst null.</summary>
    Task<AccountIdentity?> AuthenticateSessionAsync(string token, CancellationToken cancellationToken);

    /// <summary>Meldet einen Admin fuer die Verwaltungsseite an. Wer kein Admin ist, wird wie ein falsches Passwort abgewiesen.</summary>
    Task<LoginOutcomeAdmin> SignInAdminAsync(string userName, string password, CancellationToken cancellationToken);

    /// <summary>Prueft bei jeder Anfrage, ob das Konto noch ein nicht gesperrter Admin mit demselben Stempel ist.</summary>
    Task<AccountIdentity?> ValidateAdminAsync(Guid userId, string securityStamp, CancellationToken cancellationToken);
}
