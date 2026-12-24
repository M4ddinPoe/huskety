namespace Huskety.Server.Application.Auth;

/// <summary>Anmeldung mit Benutzername und Passwort.</summary>
public interface ILoginUseCase
{
    /// <summary>Liefert null, wenn Benutzername oder Passwort nicht stimmen.</summary>
    Task<LoginResult?> LoginAsync(string userName, string password, CancellationToken cancellationToken);
}
