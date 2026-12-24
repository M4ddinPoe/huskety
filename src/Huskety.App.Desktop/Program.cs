using Avalonia;
using Huskety.App.Application;
using Huskety.App.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Desktop;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        AppServices.Configure(() => new ServiceCollection()
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddAppViewModels()
            .BuildServiceProvider());
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect();
}
