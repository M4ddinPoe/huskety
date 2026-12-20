using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace Huskety.App.Android;

[Activity(
    Label = "Huskety",
    Theme = "@style/Theme.AppCompat.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity<App>;
