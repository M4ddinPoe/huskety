using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speicher fuer Server-Konten.</summary>
public interface IUserRepository
{
    Task<bool> AnyAdminAsync(CancellationToken cancellationToken);

    /// <summary>Zahl der Admins, die nicht gesperrt sind.</summary>
    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken);

    Task<User?> FindByNormalizedUserNameAsync(string normalizedUserName, CancellationToken cancellationToken);

    Task<User?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<User>> ListAsync(CancellationToken cancellationToken);

    /// <summary>Legt ein Konto an. Gibt false zurueck, wenn der Name schon vergeben ist.</summary>
    Task<bool> TryAddAsync(User user, CancellationToken cancellationToken);

    /// <summary>Speichert Aenderungen an geladenen Konten.</summary>
    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Legt den ersten Admin an. Gibt false zurueck, wenn es schon einen Admin gibt (auch bei gleichzeitigen Aufrufen).</summary>
    Task<bool> TryAddFirstAdminAsync(User admin, CancellationToken cancellationToken);
}
