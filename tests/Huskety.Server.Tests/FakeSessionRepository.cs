using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Tests;

/// <summary>Sitzungen im Speicher.</summary>
internal sealed class FakeSessionRepository : ISessionRepository
{
    public List<Session> Sessions { get; } = [];

    public Task AddAsync(Session session, CancellationToken cancellationToken)
    {
        Sessions.Add(session);
        return Task.CompletedTask;
    }

    public Task<Session?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Sessions.Find(session => session.TokenHash == tokenHash));

    public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public Task DeleteForUserAsync(Guid userId, Guid? exceptSessionId, CancellationToken cancellationToken)
    {
        Sessions.RemoveAll(session => session.UserId == userId && session.Id != exceptSessionId);
        return Task.CompletedTask;
    }
}
