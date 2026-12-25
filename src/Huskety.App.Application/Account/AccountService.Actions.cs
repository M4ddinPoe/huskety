using Huskety.App.Application.Abstractions;
using Huskety.Contracts;

namespace Huskety.App.Application.Account;

internal sealed partial class AccountService
{
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        if (Credentials() is { } credentials)
        {
            // Ohne Netz bleibt die Sitzung auf dem Server bestehen; sie laeuft nach 90 Tagen aus
            // und laesst sich von einem anderen Geraet abmelden.
            await api.LogoutAsync(credentials.Server, credentials.Token, cancellationToken);
        }

        Forget();
    }

    public async Task<AccountActionResult> ChangePasswordAsync(
        string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        if (Credentials() is not { } credentials)
        {
            return AccountActionResult.Offline;
        }

        var result = await api.ChangePasswordAsync(
            credentials.Server,
            credentials.Token,
            new ChangePasswordRequest(currentPassword, newPassword),
            cancellationToken);
        return Translate(result);
    }

    public async Task<DeviceList> ListDevicesAsync(CancellationToken cancellationToken)
    {
        if (Credentials() is not { } credentials)
        {
            return new DeviceList(AccountActionResult.Offline, []);
        }

        var result = await api.ListSessionsAsync(credentials.Server, credentials.Token, cancellationToken);
        var action = Translate(result);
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

        if (Credentials() is not { } credentials)
        {
            return AccountActionResult.Offline;
        }

        return Translate(await api.EndSessionAsync(credentials.Server, credentials.Token, device.Id, cancellationToken));
    }

    private (Uri Server, string Token)? Credentials()
    {
        var token = secrets.Load(_tokenKey);
        if (token is null || settings.SessionExpired || !Uri.TryCreate(settings.ServerAddress, UriKind.Absolute, out var server))
        {
            return null;
        }

        return (server, token);
    }

    private AccountActionResult Translate<T>(ApiResult<T> result)
    {
        if (result.Failure == ApiFailure.Unauthorized)
        {
            Expire();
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
    private void Expire()
    {
        secrets.Remove(_tokenKey);
        settings.SetSessionExpired(true);
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Forget()
    {
        secrets.Remove(_tokenKey);
        settings.Clear();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
