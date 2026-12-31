using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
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
        // Der Stand wird unter der Sperre festgehalten (auch ohne Token, etwa bei abgelaufener Sitzung); abgemeldet wird nur er.
        var (credentials, snapshot) = await CaptureAsync(CancellationToken.None);
        try
        {
            if (credentials is not null)
            {
                // Ohne Netz bleibt die Sitzung auf dem Server bestehen; sie laeuft nach 90 Tagen aus
                // und laesst sich von einem anderen Geraet abmelden.
                await api.LogoutAsync(credentials.Server, credentials.Token, cancellationToken);
            }
        }
        finally
        {
            // Nur die Sitzung vergessen, die abgemeldet wurde: war inzwischen ein anderes Konto angemeldet, bleibt es.
            await ForgetAsync(snapshot, CancellationToken.None);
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
        return await TranslateAsync(credentials, result, cancellationToken);
    }

    public async Task<DeviceList> ListDevicesAsync(CancellationToken cancellationToken)
    {
        if (await CredentialsAsync(cancellationToken) is not { } credentials)
        {
            return new DeviceList(AccountActionResult.Offline, []);
        }

        var result = await api.ListSessionsAsync(credentials.Server, credentials.Token, cancellationToken);
        var action = await TranslateAsync(credentials, result, cancellationToken);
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
        return await TranslateAsync(credentials, result, cancellationToken);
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

    private async Task<AccountActionResult> TranslateAsync<T>(
        SyncCredentials used, ApiResult<T> result, CancellationToken cancellationToken)
    {
        if (result.Failure == ApiFailure.Unauthorized)
        {
            // Nur die Sitzung sperren, deren Token abgelehnt wurde; ein inzwischen angemeldetes Konto bleibt unberuehrt.
            // Ist inzwischen eine andere Sitzung angemeldet, gehoert die 401 nicht zu ihr: kein "abgelaufen" fuer das neue Konto.
            if (!await ExpireAsync(used, cancellationToken))
            {
                return AccountActionResult.Failed;
            }
        }

        // Eine Antwort fuer eine inzwischen abgemeldete oder ersetzte Sitzung gehoert nicht dem aktuellen Konto.
        if (result.Failure == ApiFailure.None && !await IsCurrentSessionAsync(used, cancellationToken))
        {
            return AccountActionResult.Failed;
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
    /// wird danach gemeldet. Der Aufrufer haelt die Sperre.
    /// </summary>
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

    /// <summary>
    /// Das Konto wird lokal vergessen, ein Fehler des Speichers wird gemeldet. Nur, wenn noch derselbe Stand (Konto und
    /// Token, auch "nichts angemeldet" oder "abgelaufen") vorliegt; ein inzwischen angemeldetes Konto bleibt.
    /// </summary>
    private async Task ForgetAsync(AccountSnapshot expected, CancellationToken cancellationToken)
    {
        // Die Sperre wird immer freigegeben, auch wenn Clear oder ein Abonnent des Ereignisses eine Ausnahme wirft.
        await _tokenGate.WaitAsync(cancellationToken);
        try
        {
            var current = (await CaptureLockedAsync(cancellationToken)).Snapshot;
            // Eine inzwischen (etwa durch einen parallelen Sync) gesperrte Sitzung desselben Kontos ist dieselbe Sitzung.
            var sameSession = current == expected
                || (current.Key == expected.Key && current.Token is null && settings.SessionExpired);
            if (sameSession)
            {
                await ForgetLockedAsync(cancellationToken);
            }
        }
        finally
        {
            _tokenGate.Release();
        }
    }

    private async Task ForgetLockedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await secrets.RemoveAsync(_tokenKey, cancellationToken);
        }
        finally
        {
            _hasToken = false;
            settings.Clear();
            StateChanged?.Invoke(this, EventArgs.Empty);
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
