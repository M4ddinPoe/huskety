using Android.App;
using Android.Content.PM;
using Avalonia.Android;

namespace Huskety.App.Android;

// Seit Avalonia 12 ist AvaloniaMainActivity nicht mehr generisch. Die App-Klasse
// wird ueber AndroidApp (AvaloniaAndroidApplication<App>) festgelegt.
[Activity(
    Label = "Huskety",
    Theme = "@style/Theme.AppCompat.NoActionBar",
    MainLauncher = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity;
