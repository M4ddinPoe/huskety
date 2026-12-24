using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class UserRepository(HusketyDbContext db) : IUserRepository
{
    public Task<bool> AnyAdminAsync(CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => user.Role == UserRole.Admin, cancellationToken);

    public Task<User?> FindByNormalizedUserNameAsync(string normalizedUserName, CancellationToken cancellationToken) =>
        db.Users.FirstOrDefaultAsync(user => user.NormalizedUserName == normalizedUserName, cancellationToken);

    public async Task AddAsync(User user, CancellationToken cancellationToken)
    {
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
    }
}
