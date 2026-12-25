using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

public sealed partial class AccountViewModel
{
    [ObservableProperty]
    private string _currentPassword = string.Empty;

    [ObservableProperty]
    private string _newPassword = string.Empty;

    public ObservableCollection<DeviceItemViewModel> Devices { get; } = [];

    [RelayCommand]
    private Task ChangePasswordAsync() => GuardAsync(async token =>
    {
        var result = await _account.ChangePasswordAsync(CurrentPassword, NewPassword, token);
        if (result == AccountActionResult.Success)
        {
            CurrentPassword = string.Empty;
            NewPassword = string.Empty;
        }

        Message = result == AccountActionResult.Success ? Strings.AccountPasswordChanged : ActionMessage(result);
        if (result == AccountActionResult.Success)
        {
            await LoadDevicesAsync(token);
        }
    });

    [RelayCommand]
    private Task EndDeviceAsync(DeviceItemViewModel device) => GuardAsync(async token =>
    {
        var result = await _account.EndDeviceAsync(device.Device, token);
        if (result != AccountActionResult.Success)
        {
            // "Abgelehnt" heisst hier nicht "falsches Passwort" (etwa Geraet bereits entfernt).
            Message = result == AccountActionResult.Rejected ? Strings.AccountActionFailed : ActionMessage(result);
            return;
        }

        Message = string.Empty;
        if (device.IsCurrent)
        {
            Devices.Clear();
            return;
        }

        await LoadDevicesAsync(token);
    });

    private async Task LoadDevicesAsync(CancellationToken token)
    {
        var list = await _account.ListDevicesAsync(token);
        Devices.Clear();
        foreach (var device in list.Devices)
        {
            Devices.Add(new DeviceItemViewModel(device));
        }

        if (list.Result is AccountActionResult.Failed or AccountActionResult.Rejected)
        {
            Message = Strings.AccountActionFailed;
        }
        else if (list.Result == AccountActionResult.PasswordChangeRequired)
        {
            Message = Strings.AccountPasswordChangeRequired;
        }
    }

    private static string ActionMessage(AccountActionResult result) => result switch
    {
        AccountActionResult.Offline => Strings.AccountOffline,
        AccountActionResult.Rejected => Strings.AccountPasswordRejected,
        AccountActionResult.Locked => Strings.AccountErrorLocked,
        AccountActionResult.PasswordChangeRequired => Strings.AccountPasswordChangeRequired,
        AccountActionResult.SessionExpired => Strings.SessionExpiredTitle,
        _ => Strings.AccountActionFailed,
    };
}
