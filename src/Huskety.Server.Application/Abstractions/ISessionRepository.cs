using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speicher fuer Sitzungen. Gespeichert wird nur der Hash des Tokens.</summary>
public interface ISessionRepository
{
    Task AddAsync(Session session, CancellationToken cancellationToken);
}
