using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Accounts;

/// <summary>Konten verwalten (nur fuer Admins, die Pruefung der Rolle liegt in der Verwaltungsseite).</summary>
public interface IAccountAdminUseCase
{
    Task<IReadOnlyList<AccountSummary>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Legt ein Konto mit Rolle Nutzer und Einmal-Passwort an.</summary>
    Task<AccountResult> CreateAsync(string userName, CancellationToken cancellationToken);

    /// <summary>Sperrt das Konto und beendet sofort alle Sitzungen.</summary>
    Task<AccountOutcome> LockAsync(Guid actorId, Guid targetId, CancellationToken cancellationToken);

    Task<AccountOutcome> UnlockAsync(Guid targetId, CancellationToken cancellationToken);

    /// <summary>Setzt ein Einmal-Passwort und beendet alle Sitzungen des Kontos.</summary>
    Task<AccountResult> ResetPasswordAsync(Guid targetId, CancellationToken cancellationToken);

    Task<AccountOutcome> SetRoleAsync(Guid actorId, Guid targetId, UserRole role, CancellationToken cancellationToken);

    /// <summary>Loescht Konto und alle Daten endgueltig. <paramref name="confirmation"/> muss der Benutzername sein.</summary>
    Task<AccountOutcome> DeleteAsync(Guid actorId, Guid targetId, string confirmation, CancellationToken cancellationToken);
}
