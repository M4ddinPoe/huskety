using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService
{
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        if (await CredentialsAsync() is { } credentials)
        {
            // Ohne Netz bleibt die Sitzung auf dem Server bestehen; sie laeuft nach 90 Tagen aus
            // und laesst sich von einem anderen Geraet abmelden.
            await api.LogoutAsync(credentials.Server, credentials.Token, cancellationToken);
        }

        await ForgetAsync();
    }

    public async Task<AccountActionResult> ChangePasswordAsync(
        string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        if (await CredentialsAsync() is not { } credentials)
        {
            return AccountActionResult.Offline;
        }

        var result = await api.ChangePasswordAsync(
            credentials.Server,
            credentials.Token,
            new ChangePasswordRequest(currentPassword, newPassword),
            cancellationToken);
        return await TranslateAsync(result);
    }

    public async Task<DeviceList> ListDevicesAsync(CancellationToken cancellationToken)
    {
        if (await CredentialsAsync() is not { } credentials)
        {
            return new DeviceList(AccountActionResult.Offline, []);
        }

        var result = await api.ListSessionsAsync(credentials.Server, credentials.Token, cancellationToken);
        var action = await TranslateAsync(result);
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

        if (await CredentialsAsync() is not { } credentials)
        {
            return AccountActionResult.Offline;
        }

        return await TranslateAsync(await api.EndSessionAsync(credentials.Server, credentials.Token, device.Id, cancellationToken));
    }

    /// <summary>Liest das Token; ein Fehler des Speichers zaehlt als "kein Token", damit die App offline weiterarbeitet.</summary>
    private async Task<string?> LoadTokenAsync()
    {
        try
        {
            return await secrets.LoadAsync(_tokenKey);
        }
        catch (SecretStoreException)
        {
            return null;
        }
    }

    private async Task<(Uri Server, string Token)?> CredentialsAsync()
    {
        var token = await LoadTokenAsync();
        if (token is null || settings.SessionExpired || !Uri.TryCreate(settings.ServerAddress, UriKind.Absolute, out var server))
        {
            return null;
        }

        return (server, token);
    }

    private async Task<AccountActionResult> TranslateAsync<T>(ApiResult<T> result)
    {
        if (result.Failure == ApiFailure.Unauthorized)
        {
            await ExpireAsync();
        }

        return result.Failure switch
        {
            ApiFailure.None => AccountActionResult.Success,
            ApiFailure.Unauthorized => AccountActionResult.SessionExpired,
            ApiFailure.Network => AccountActionResult.Offline,
            ApiFailure.Locked => AccountActionResult.Locked,
            ApiFailure.InvalidCredentials or ApiFailure.Validation or ApiFailure.NotFound => AccountActionResult.Rejected,
            _ => AccountActionResult.Failed,
        };
    }

    /// <summary>Das Token ist ungueltig: entfernen, Name und Adresse fuer die neue Anmeldung behalten.</summary>
    private async Task ExpireAsync()
    {
        await secrets.RemoveAsync(_tokenKey);
        _hasToken = false;
        settings.SetSessionExpired(true);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task ForgetAsync()
    {
        await secrets.RemoveAsync(_tokenKey);
        _hasToken = false;
        settings.Clear();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
