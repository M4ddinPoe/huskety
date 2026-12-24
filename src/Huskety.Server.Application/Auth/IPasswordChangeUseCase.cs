namespace Huskety.Server.Application.Auth;

/// <summary>Passwortwechsel des angemeldeten Kontos, auch nach einem Einmal-Passwort.</summary>
public interface IPasswordChangeUseCase
{
    /// <summary>
    /// Wechselt das Passwort und beendet alle Sitzungen des Kontos ausser <paramref name="keepSessionId"/>.
    /// Ohne <paramref name="keepSessionId"/> (Verwaltungsseite) endet auch die eigene Anmeldung.
    /// </summary>
    Task<PasswordChangeOutcome> ChangeAsync(
        Guid userId,
        Guid? keepSessionId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken);
}
