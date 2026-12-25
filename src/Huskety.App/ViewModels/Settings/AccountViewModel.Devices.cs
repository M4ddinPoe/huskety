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
    private async Task ChangePasswordAsync()
    {
        var result = await _account.ChangePasswordAsync(CurrentPassword, NewPassword, CancellationToken.None);
        if (result == AccountActionResult.Success)
        {
            CurrentPassword = string.Empty;
            NewPassword = string.Empty;
        }

        Message = result == AccountActionResult.Success ? Strings.AccountPasswordChanged : ActionMessage(result);
        if (result == AccountActionResult.Success)
        {
            await LoadDevicesAsync();
        }
    }

    [RelayCommand]
    private async Task EndDeviceAsync(DeviceItemViewModel device)
    {
        var result = await _account.EndDeviceAsync(device.Device, CancellationToken.None);
        if (result != AccountActionResult.Success)
        {
            Message = ActionMessage(result);
            return;
        }

        Message = string.Empty;
        if (device.IsCurrent)
        {
            Devices.Clear();
            return;
        }

        await LoadDevicesAsync();
    }

    private async Task LoadDevicesAsync()
    {
        var list = await _account.ListDevicesAsync(CancellationToken.None);
        Devices.Clear();
        foreach (var device in list.Devices)
        {
            Devices.Add(new DeviceItemViewModel(device));
        }

        if (list.Result is AccountActionResult.Failed or AccountActionResult.Rejected)
        {
            Message = Strings.AccountActionFailed;
        }
    }

    private static string ActionMessage(AccountActionResult result) => result switch
    {
        AccountActionResult.Offline => Strings.AccountOffline,
        AccountActionResult.Rejected => Strings.AccountPasswordRejected,
        AccountActionResult.Locked => Strings.AccountErrorLocked,
        AccountActionResult.SessionExpired => Strings.SessionExpiredTitle,
        _ => Strings.AccountActionFailed,
    };
}
