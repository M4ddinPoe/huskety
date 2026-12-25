using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class SessionManagementUseCase(ISessionRepository sessions, TimeProvider time) : ISessionManagementUseCase
{
    public async Task<IReadOnlyList<SessionSummary>> ListAsync(
        Guid userId, Guid? currentSessionId, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var all = await sessions.ListForUserAsync(userId, cancellationToken);
        return all
            .Where(session => session.ExpiresAt > now)
            .OrderByDescending(session => session.LastUsedAt)
            .Select(session => new SessionSummary(
                session.Id, session.DeviceName, session.CreatedAt, session.LastUsedAt, session.Id == currentSessionId))
            .ToList();
    }

    public Task<bool> EndAsync(Guid userId, Guid sessionId, CancellationToken cancellationToken) =>
        sessions.DeleteOwnAsync(userId, sessionId, cancellationToken);
}
