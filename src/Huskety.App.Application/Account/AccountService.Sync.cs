using Huskety.App.Application.Sync;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService : ISyncCredentials
{
    async Task<SyncCredentials?> ISyncCredentials.GetAsync(CancellationToken cancellationToken)
    {
        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return null;
        }

        var key = credentials.Server.GetLeftPart(UriPartial.Authority) + "|" + (settings.UserName ?? string.Empty);
        return new SyncCredentials(credentials.Server, credentials.Token, key);
    }

    Task ISyncCredentials.ExpireAsync(CancellationToken cancellationToken) => ExpireAsync(cancellationToken);
}
