using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

/// <summary>
/// Prueft Benutzername und Passwort samt Drosselung. Falsches Passwort, unbekanntes und gesperrtes Konto
/// sind nicht zu unterscheiden, damit nichts ueber Konten verraten wird.
/// </summary>
internal sealed class CredentialVerifier(IUserRepository users, IPasswordService passwords, ILoginThrottle throttle)
{
    private const int _maxLoginNameLength = 100;

    /// <returns>Das Konto bei Erfolg. Sonst null, bei Drosselung mit der Wartezeit.</returns>
    public async Task<(User? User, TimeSpan? RetryAfter)> VerifyAsync(
        string userName,
        string password,
        CancellationToken cancellationToken)
    {
        // Bewusst nicht die strenge Namensregel: Konten, die vor ihr angelegt wurden, muessen sich weiter anmelden
        // koennen. Leere oder uebergrosse Namen belegen keinen Platz in der Drosselung.
        if (string.IsNullOrWhiteSpace(userName) || userName.Length > _maxLoginNameLength)
        {
            return (null, null);
        }

        var account = User.Normalize(userName);
        var user = await users.FindByNormalizedUserNameAsync(account, cancellationToken);
        if (throttle.TryEnter(account) is { } retryAfter)
        {
            return (null, retryAfter);
        }

        var passwordMatches = passwords.Verify(user?.PasswordHash, password);
        if (user is null || !passwordMatches || user.IsLocked)
        {
            return (null, null);
        }

        throttle.Reset(account);
        return (user, null);
    }
}
