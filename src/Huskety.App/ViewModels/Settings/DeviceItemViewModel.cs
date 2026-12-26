using System.Globalization;
using Huskety.App.Application.Account;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Eine Zeile der Geraeteliste im Bereich "Konto".</summary>
public sealed class DeviceItemViewModel(DeviceDto device)
{
    public DeviceDto Device { get; } = device;

    public string Name { get; } = device.Name;

    public bool IsCurrent { get; } = device.IsCurrent;

    public string Detail { get; } = device.IsCurrent
        ? Strings.AccountThisDevice
        : Strings.Format(nameof(Strings.AccountLastUsed), device.LastUsedAt.LocalDateTime.ToString("g", CultureInfo.CurrentCulture));
}
