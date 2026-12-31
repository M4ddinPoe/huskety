using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService
{
    /// <summary>
    /// Das Konto wird lokal immer vergessen, auch wenn der Widerruf beim Server scheitert oder abgebrochen wird: Abmelden
    /// geht auch offline.
    /// </summary>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        try
        {
            if (await CredentialsAsync(cancellationToken) is { } credentials)
            {
                // Ohne Netz bleibt die Sitzung auf dem Server bestehen; sie laeuft nach 90 Tagen aus
                // und laesst sich von einem anderen Geraet abmelden.
                await api.LogoutAsync(credentials.Server, credentials.Token, cancellationToken);
            }
        }
        finally
        {
            await ForgetAsync(CancellationToken.None);
        }
    }

    public async Task<AccountActionResult> ChangePasswordAsync(
        string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return AccountActionResult.Offline;
        }

        var result = await api.ChangePasswordAsync(
            credentials.Server,
            credentials.Token,
            new ChangePasswordRequest(currentPassword, newPassword),
            cancellationToken);
        return await TranslateAsync(result, cancellationToken);
    }

    public async Task<DeviceList> ListDevicesAsync(CancellationToken cancellationToken)
    {
        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return new DeviceList(AccountActionResult.Offline, []);
        }

        var result = await api.ListSessionsAsync(credentials.Server, credentials.Token, cancellationToken);
        var action = await TranslateAsync(result, cancellationToken);
        IReadOnlyList<DeviceDto> devices = action == AccountActionResult.Success
            ? result.Value!.Select(item => new DeviceDto(item.Id, item.DeviceName, item.LastUsedAt, item.Current)).ToList()
            : [];
        return new DeviceList(action, devices);
    }

    public async Task<AccountActionResult> EndDeviceAsync(DeviceDto device, CancellationToken cancellationToken)
    {
        if (device.IsCurrent)
        {
            await SignOutAsync(cancellationToken);
            return AccountActionResult.Success;
        }

        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return AccountActionResult.Offline;
        }

        var result = await api.EndSessionAsync(credentials.Server, credentials.Token, device.Id, cancellationToken);
        return await TranslateAsync(result, cancellationToken);
    }

    /// <summary>Liest das Token; ein Fehler des Speichers zaehlt als "kein Token", damit die App offline weiterarbeitet.</summary>
    private async Task<string?> LoadTokenAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await secrets.LoadAsync(_tokenKey, cancellationToken);
        }
        catch (SecretStoreException)
        {
            return null;
        }
    }

    private async Task<(Uri Server, string Token)?> CredentialsAsync(CancellationToken cancellationToken)
    {
        var token = await LoadTokenAsync(cancellationToken);
        if (token is null || settings.SessionExpired || !Uri.TryCreate(settings.ServerAddress, UriKind.Absolute, out var server))
        {
            return null;
        }

        return (server, token);
    }

    private async Task<AccountActionResult> TranslateAsync<T>(ApiResult<T> result, CancellationToken cancellationToken)
    {
        if (result.Failure == ApiFailure.Unauthorized)
        {
            await ExpireAsync(cancellationToken);
        }

        return result.Failure switch
        {
            ApiFailure.None => AccountActionResult.Success,
            ApiFailure.Unauthorized => AccountActionResult.SessionExpired,
            ApiFailure.Network => AccountActionResult.Offline,
            ApiFailure.Locked => AccountActionResult.Locked,
            ApiFailure.PasswordChangeRequired => AccountActionResult.PasswordChangeRequired,
            ApiFailure.InvalidCredentials or ApiFailure.Validation or ApiFailure.NotFound => AccountActionResult.Rejected,
            _ => AccountActionResult.Failed,
        };
    }

    /// <summary>
    /// Das Token ist ungueltig: entfernen, Name und Adresse fuer die neue Anmeldung behalten. Der lokale Zustand wird
    /// auch dann gesetzt, wenn das Entfernen scheitert (die Markierung "abgelaufen" sperrt ein altes Token); der Fehler
    /// wird danach gemeldet.
    /// </summary>
    private async Task ExpireAsync(CancellationToken cancellationToken)
    {
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            await ExpireLockedAsync(cancellationToken);
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    /// <summary>Wie <see cref="ExpireAsync"/>, der Aufrufer haelt bereits die Sperre.</summary>
    private async Task ExpireLockedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await secrets.RemoveAsync(_tokenKey, cancellationToken);
        }
        finally
        {
            _hasToken = false;
            settings.SetSessionExpired(true);
            StateChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Wie <see cref="ExpireAsync"/>: das Konto wird lokal immer vergessen, ein Fehler des Speichers wird gemeldet.</summary>
    private async Task ForgetAsync(CancellationToken cancellationToken)
    {
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            await secrets.RemoveAsync(_tokenKey, cancellationToken);
        }
        finally
        {
            // Die Sperre wird immer freigegeben, auch wenn Clear oder ein Abonnent des Ereignisses eine Ausnahme wirft.
            try
            {
                _hasToken = false;
                settings.Clear();
                StateChanged?.Invoke(this, EventArgs.Empty);
            }
            finally
            {
                _tokenGate.Release();
            }
        }
    }

    /// <summary>Ein Token ohne Konto ist unbrauchbar; entfernen, ein Fehler dabei ist nicht kritisch.</summary>
    private async Task TryRemoveOrphanAsync(CancellationToken cancellationToken)
    {
        try
        {
            await secrets.RemoveAsync(_tokenKey, cancellationToken);
        }
        catch (SecretStoreException)
        {
            // Ohne Serveradresse bleibt der Zustand "lokal"; beim naechsten Anmelden wird das Token ueberschrieben.
        }
    }
}
