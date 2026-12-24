using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using Huskety.App.Application;
using Huskety.App.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android;

[Application]
public sealed class AndroidApp : AvaloniaAndroidApplication<App>
{
    public AndroidApp(nint javaReference, JniHandleOwnership transfer)
        : base(javaReference, transfer)
    {
    }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        AppServices.Configure(() => new ServiceCollection()
            .AddAppInfrastructure()
            .AddAppApplication()
            .AddAppViewModels()
            .BuildServiceProvider());
        return base.CustomizeAppBuilder(builder);
    }
}
