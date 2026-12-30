using Avalonia;
using Huskety.App.Application;
using Huskety.App.Desktop.Reminders;
using Huskety.App.Desktop.Scan;
using Huskety.App.Infrastructure;
using Huskety.App.Reminders;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Einmal festgehalten, damit Start und Leisten den Neuaufbau nach einem Sprachwechsel ueberstehen (US-502a).
        var startedAt = TimeProvider.System.GetUtcNow();
        var reminders = new DesktopReminderNotices(OperatingSystem.IsLinux() ? new FreeDesktopReminderNotifier() : null);
        AppServices.Configure(() => new ServiceCollection()
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddDesktopReminders(startedAt)
            .AddDesktopReminderNotices(reminders)
            .AddDesktopScan()
            .AddAppViewModels()
            .BuildServiceProvider());
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect();
}
