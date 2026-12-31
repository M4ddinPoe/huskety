using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService
{
    public async Task<AccessTokenList> ListAccessTokensAsync(CancellationToken cancellationToken)
    {
        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return new AccessTokenList(AccountActionResult.Offline, []);
        }

        var result = await api.ListAccessTokensAsync(credentials.Server, credentials.Token, cancellationToken);
        var action = await TranslateAsync(credentials, result, cancellationToken);
        IReadOnlyList<AccessTokenDto> tokens = action == AccountActionResult.Success
            ? result.Value!.Select(ToDto).ToList()
            : [];
        return new AccessTokenList(action, tokens);
    }

    public async Task<NewAccessToken> CreateAccessTokenAsync(
        string name, bool canWrite, DateTimeOffset? expiresAt, CancellationToken cancellationToken)
    {
        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return new NewAccessToken(AccountActionResult.Offline, null);
        }

        var request = new CreateAccessTokenRequest(name, canWrite ? AccessLevels.ReadWrite : AccessLevels.Read, expiresAt);
        var result = await api.CreateAccessTokenAsync(credentials.Server, credentials.Token, request, cancellationToken);
        var action = await TranslateAsync(credentials, result, cancellationToken);
        return new NewAccessToken(action, action == AccountActionResult.Success ? result.Value!.Token : null);
    }

    public async Task<AccountActionResult> RevokeAccessTokenAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return AccountActionResult.Offline;
        }

        var result = await api.RevokeAccessTokenAsync(credentials.Server, credentials.Token, id, cancellationToken);
        return await TranslateAsync(credentials, result, cancellationToken);
    }

    private static AccessTokenDto ToDto(AccessTokenResponse item) => new(
        item.Id, item.Name, item.Access == AccessLevels.ReadWrite, item.CreatedAt, item.LastUsedAt, item.ExpiresAt);
}
