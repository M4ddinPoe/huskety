using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests;

/// <summary>Konten im Speicher. Das Speichern laesst sich anhalten oder zum Scheitern bringen.</summary>
internal sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public Exception? AddFailure { get; set; }

    public Task AddGate { get; set; } = Task.CompletedTask;

    /// <summary>Simuliert, dass ein anderer Server den Admin erst nach der ersten Pruefung anlegt.</summary>
    public bool HideExistingAdmins { get; set; }

    public Task<bool> AnyAdminAsync(CancellationToken cancellationToken) =>
        Task.FromResult(!HideExistingAdmins && Users.Exists(user => user.Role == UserRole.Admin));

    public Task<User?> FindByNormalizedUserNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        Task.FromResult(Users.Find(user => user.NormalizedUserName == normalizedUserName));

    public async Task<bool> TryAddFirstAdminAsync(User admin, CancellationToken cancellationToken)
    {
        await AddGate;
        if (AddFailure is not null)
        {
            throw AddFailure;
        }

        if (Users.Exists(user => user.Role == UserRole.Admin))
        {
            return false;
        }

        Users.Add(admin);
        return true;
    }
}
