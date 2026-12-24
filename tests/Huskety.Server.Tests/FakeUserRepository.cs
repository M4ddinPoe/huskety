using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests;

/// <summary>Konten im Speicher. Das Speichern laesst sich anhalten oder zum Scheitern bringen.</summary>
internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Exception? AddFailure { get; set; }

    public Task AddGate { get; set; } = Task.CompletedTask;

    public Task<bool> AnyAdminAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Users.Exists(user => user.Role == UserRole.Admin));

    public Task<User?> FindByNormalizedUserNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        Task.FromResult(Users.Find(user => user.NormalizedUserName == normalizedUserName));

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        await AddGate;
        if (AddFailure is not null)
        {
            throw AddFailure;
        }

        Users.Add(user);
    }
}
