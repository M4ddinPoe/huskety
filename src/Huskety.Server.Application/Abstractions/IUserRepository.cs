using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speicher fuer Server-Konten.</summary>
public interface IUserRepository
{
    Task<bool> AnyAdminAsync(CancellationToken cancellationToken);

    Task<User?> FindByNormalizedUserNameAsync(string normalizedUserName, CancellationToken cancellationToken);

    Task AddAsync(User user, CancellationToken cancellationToken);
}
