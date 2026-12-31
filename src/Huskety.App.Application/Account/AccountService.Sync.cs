using Huskety.App.Application.Sync;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService : ISyncCredentials
{
    /// <summary>Konto und Token zu einem Zeitpunkt, auch bei abgelaufener oder fehlender Anmeldung (Token dann <c>null</c>).</summary>
    private sealed record AccountSnapshot(string? Key, string? Token);

    Task<bool> ISyncCredentials.IsCurrentAsync(SyncCredentials used, CancellationToken cancellationToken) =>
        IsCurrentSessionAsync(used, cancellationToken);

    private async Task<bool> IsCurrentSessionAsync(SyncCredentials used, CancellationToken cancellationToken)
    {
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            return await IsSessionAsync(used, cancellationToken);
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    Task<SyncCredentials?> ISyncCredentials.GetAsync(CancellationToken cancellationToken) => CredentialsAsync(cancellationToken);

    Task<bool> ISyncCredentials.ExpireAsync(SyncCredentials used, CancellationToken cancellationToken) =>
        ExpireAsync(used, cancellationToken);

    /// <summary>
    /// Unter der Sperre: Konto und Token einer laufenden Anmeldung werden nie halb gelesen. Die Sitzung wird hier
    /// festgehalten; spaetere Sperrung und Abmeldung gelten nur fuer sie.
    /// </summary>
    private async Task<SyncCredentials?> CredentialsAsync(CancellationToken cancellationToken) =>
        (await CaptureAsync(cancellationToken)).Credentials;

    private async Task<(SyncCredentials? Credentials, AccountSnapshot Snapshot)> CaptureAsync(CancellationToken cancellationToken)
    {
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            return await CaptureLockedAsync(cancellationToken);
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    /// <summary>Der Aufrufer haelt die Sperre.</summary>
    private async Task<(SyncCredentials? Credentials, AccountSnapshot Snapshot)> CaptureLockedAsync(
        CancellationToken cancellationToken)
    {
        var token = await LoadTokenAsync(cancellationToken);
        var hasServer = Uri.TryCreate(settings.ServerAddress, UriKind.Absolute, out var server);
        var key = hasServer ? KeyOf(server!) : null;
        var credentials = token is null || settings.SessionExpired || !hasServer ? null : new SyncCredentials(server!, token, key!);
        return (credentials, new AccountSnapshot(key, token));
    }

    /// <summary>Sperrt die Sitzung <paramref name="used"/>, aber nur, wenn sie noch die angemeldete ist.</summary>
    private async Task<bool> ExpireAsync(SyncCredentials used, CancellationToken cancellationToken)
    {
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            if (!await IsSessionAsync(used, cancellationToken))
            {
                return false;
            }

            await ExpireLockedAsync(cancellationToken);
            return true;
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    /// <summary>
    /// Ist noch dieselbe Sitzung angemeldet: gleiches Konto und gleiches Token. Der Aufrufer haelt die Sperre. Eine
    /// bereits als abgelaufen markierte Sitzung desselben Kontos gilt weiter als dieselbe; eine neue Anmeldung hebt die
    /// Markierung auf und bringt ein neues Token mit.
    /// </summary>
    private async Task<bool> IsSessionAsync(SyncCredentials used, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(settings.ServerAddress, UriKind.Absolute, out var server) || KeyOf(server) != used.Key)
        {
            return false;
        }

        return settings.SessionExpired || await LoadTokenAsync(cancellationToken) == used.Token;
    }

    private string KeyOf(Uri server) => server.GetLeftPart(UriPartial.Authority) + "|" + (settings.UserName ?? string.Empty);
}
