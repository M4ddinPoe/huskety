using Huskety.Domain.Accounts;

namespace Huskety.Server.Application.Auth;

/// <summary>Verwaltung und Pruefung persoenlicher Zugriffstokens.</summary>
public interface IAccessTokenUseCase
{
    Task<CreateAccessTokenResult> CreateAsync(
        Guid userId, string? name, AccessRight right, DateTimeOffset? expiresAt, CancellationToken cancellationToken);

    /// <summary>Alle Tokens des Kontos, auch abgelaufene, neueste zuerst.</summary>
    Task<IReadOnlyList<AccessTokenSummary>> ListAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Widerruft ein Token sofort. <c>false</c>, wenn es nicht existiert oder einem anderen Konto gehoert.</summary>
    Task<bool> RevokeAsync(Guid userId, Guid tokenId, CancellationToken cancellationToken);

    /// <summary>Liefert das Konto zu einem gueltigen Token und merkt sich die Nutzung. Sonst null.</summary>
    Task<AccountIdentity?> AuthenticateAsync(string token, CancellationToken cancellationToken);
}
