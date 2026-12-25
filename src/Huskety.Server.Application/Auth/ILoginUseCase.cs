namespace Huskety.Server.Application.Auth;

/// <summary>Anmeldung mit Benutzername und Passwort.</summary>
public interface ILoginUseCase
{
    /// <summary>Prueft die Zugangsdaten. Nach zu vielen Fehlversuchen ist das Konto voruebergehend gesperrt.</summary>
    Task<LoginOutcome> LoginAsync(string userName, string password, string? deviceName, CancellationToken cancellationToken);
}
