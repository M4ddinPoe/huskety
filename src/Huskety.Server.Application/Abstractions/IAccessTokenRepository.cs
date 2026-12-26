using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Abstractions;

/// <summary>Speicher fuer persoenliche Zugriffstokens. Gespeichert wird nur der Hash des Tokens.</summary>
public interface IAccessTokenRepository
{
    Task AddAsync(AccessToken token, CancellationToken cancellationToken);

    Task<AccessToken?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccessToken>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Loescht ein Token, aber nur wenn es dem Konto gehoert. <c>false</c>, wenn nichts geloescht wurde.</summary>
    Task<bool> DeleteOwnAsync(Guid userId, Guid tokenId, CancellationToken cancellationToken);

    /// <summary>Speichert die Nutzung eines geladenen Tokens.</summary>
    Task SaveAsync(CancellationToken cancellationToken);
}
