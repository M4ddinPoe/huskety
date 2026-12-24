using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speicher fuer Sitzungen. Gespeichert wird nur der Hash des Tokens.</summary>
public interface ISessionRepository
{
    Task AddAsync(Session session, CancellationToken cancellationToken);

    Task<Session?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Speichert die Verlaengerung einer geladenen Sitzung.</summary>
    Task SaveAsync(CancellationToken cancellationToken);

    /// <summary>Beendet die Sitzungen eines Kontos, ausser <paramref name="exceptSessionId"/>.</summary>
    Task DeleteForUserAsync(Guid userId, Guid? exceptSessionId, CancellationToken cancellationToken);
}
