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

        return new SyncCredentials(credentials.Server, credentials.Token, KeyOf(credentials.Server));
    }

    Task ISyncCredentials.ExpireAsync(string key, CancellationToken cancellationToken) =>
        Uri.TryCreate(settings.ServerAddress, UriKind.Absolute, out var server) && KeyOf(server) == key
            ? ExpireAsync(cancellationToken)
            : Task.CompletedTask;

    private string KeyOf(Uri server) => server.GetLeftPart(UriPartial.Authority) + "|" + (settings.UserName ?? string.Empty);

    Task ISyncCredentials.ExpireAsync(CancellationToken cancellationToken) => ExpireAsync(cancellationToken);
}
