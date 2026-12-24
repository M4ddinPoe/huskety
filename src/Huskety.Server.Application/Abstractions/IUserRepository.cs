using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speicher fuer Server-Konten.</summary>
public interface IUserRepository
{
    Task<bool> AnyAdminAsync(CancellationToken cancellationToken);

    Task<User?> FindByNormalizedUserNameAsync(string normalizedUserName, CancellationToken cancellationToken);

    /// <summary>Legt den ersten Admin an. Gibt false zurueck, wenn es schon einen Admin gibt (auch bei gleichzeitigen Aufrufen).</summary>
    Task<bool> TryAddFirstAdminAsync(User admin, CancellationToken cancellationToken);
}
