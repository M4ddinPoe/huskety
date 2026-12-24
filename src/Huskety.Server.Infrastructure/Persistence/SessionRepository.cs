using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Infrastructure.Persistence;

internal sealed class SessionRepository(HusketyDbContext db) : ISessionRepository
{
    public async Task AddAsync(Session session, CancellationToken cancellationToken)
    {
        db.Sessions.Add(session);
        await db.SaveChangesAsync(cancellationToken);
    }
}
