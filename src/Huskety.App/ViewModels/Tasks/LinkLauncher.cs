using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Oeffnet eine Adresse ueber den Startdienst der Plattform (Desktop und Android).</summary>
internal static class LinkLauncher
{
    public static async Task OpenAsync(Uri uri)
    {
        var lifetime = Avalonia.Application.Current?.ApplicationLifetime;
        TopLevel? top = lifetime switch
        {
            IClassicDesktopStyleApplicationLifetime desktop => desktop.MainWindow,
            ISingleViewApplicationLifetime single => TopLevel.GetTopLevel(single.MainView),
            _ => null,
        };

        if (top is not null)
        {
            await top.Launcher.LaunchUriAsync(uri);
        }
    }
}
