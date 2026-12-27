using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class AccessTokenRepository(HusketyDbContext db) : IAccessTokenRepository
{
    public async Task AddAsync(AccessToken token, CancellationToken cancellationToken)
    {
        db.AccessTokens.Add(token);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<AccessToken?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.AccessTokens.FirstOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<AccessToken>> ListForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.AccessTokens.AsNoTracking().Where(token => token.UserId == userId).ToListAsync(cancellationToken);

    public async Task<bool> DeleteOwnAsync(Guid userId, Guid tokenId, CancellationToken cancellationToken) =>
        await db.AccessTokens
            .Where(token => token.UserId == userId && token.Id == tokenId)
            .ExecuteDeleteAsync(cancellationToken) > 0;

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
