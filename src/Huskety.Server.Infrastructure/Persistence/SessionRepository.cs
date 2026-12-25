using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class SessionRepository(HusketyDbContext db) : ISessionRepository
{
    public async Task AddAsync(Session session, CancellationToken cancellationToken)
    {
        db.Sessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
    }

    public Task<Session?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        db.Sessions.FirstOrDefaultAsync(session => session.TokenHash == tokenHash, cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    public Task DeleteForUserAsync(Guid userId, Guid? exceptSessionId, CancellationToken cancellationToken) =>
        db.Sessions
            .Where(session => session.UserId == userId && (exceptSessionId == null || session.Id != exceptSessionId))
            .ExecuteDeleteAsync(cancellationToken);
}
