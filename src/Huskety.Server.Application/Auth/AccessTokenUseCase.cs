using Huskety.Domain.Accounts;
using Huskety.Server.Application.Abstractions;

namespace Huskety.Server.Application.Auth;

internal sealed class AccessTokenUseCase(
    IAccessTokenRepository tokens,
    IUserRepository users,
    TimeProvider time) : IAccessTokenUseCase
{
    private static readonly TimeSpan _usageInterval = TimeSpan.FromMinutes(10);

    public async Task<CreateAccessTokenResult> CreateAsync(
        Guid userId, string? name, AccessRight right, DateTimeOffset? expiresAt, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        if (!AccessToken.IsValidName(name))
        {
            return CreateAccessTokenResult.Invalid("name");
        }

        if (expiresAt is { } expiry && expiry <= now)
        {
            return CreateAccessTokenResult.Invalid("expiresAt");
        }

        var (value, hash) = AccessTokenValue.Generate();
        var token = AccessToken.Create(userId, name!, hash, right, now, expiresAt);
        await tokens.AddAsync(token, cancellationToken);
        return new CreateAccessTokenResult(value, ToSummary(token), null);
    }

    public async Task<IReadOnlyList<AccessTokenSummary>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        var all = await tokens.ListForUserAsync(userId, cancellationToken);
        return all.OrderByDescending(token => token.CreatedAt).Select(ToSummary).ToList();
    }

    public Task<bool> RevokeAsync(Guid userId, Guid tokenId, CancellationToken cancellationToken) =>
        tokens.DeleteOwnAsync(userId, tokenId, cancellationToken);

    public async Task<AccountIdentity?> AuthenticateAsync(string token, CancellationToken cancellationToken)
    {
        if (!AccessTokenValue.LooksLikeAccessToken(token))
        {
            return null;
        }

        var stored = await tokens.FindByTokenHashAsync(SessionToken.Hash(token), cancellationToken);
        var now = time.GetUtcNow();
        if (stored is null || stored.IsExpired(now))
        {
            return null;
        }

        var user = await users.FindByIdAsync(stored.UserId, cancellationToken);
        if (user is null || user.IsLocked)
        {
            return null;
        }

        if (stored.LastUsedAt is not { } last || now - last >= _usageInterval)
        {
            stored.MarkUsed(now);
            await tokens.SaveAsync(cancellationToken);
        }

        return new AccountIdentity(
            user.Id,
            user.UserName,
            user.Role == UserRole.Admin,
            user.MustChangePassword,
            user.SecurityStamp,
            AccessTokenId: stored.Id,
            CanWrite: stored.CanWrite);
    }

    private static AccessTokenSummary ToSummary(AccessToken token) =>
        new(token.Id, token.Name, token.Right, token.CreatedAt, token.LastUsedAt, token.ExpiresAt);
}
