using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Views;
using Avalonia.Android;
using Huskety.App.Android.Reminders;

namespace Huskety.App.Android;

// Seit Avalonia 12 ist AvaloniaMainActivity nicht mehr generisch. Die App-Klasse
// wird ueber AndroidApp (AvaloniaAndroidApplication<App>) festgelegt.
// SingleTop: Das Antippen einer Erinnerungsmeldung erreicht die laufende Aktivitaet ueber OnNewIntent statt einer zweiten.
// AdjustResize: Die Tastatur verkleinert das Fenster statt es zu verschieben. Wo Android das nicht mehr tut (randlose
// Darstellung ab Android 15), schafft SoftKeyboardSpace in der gemeinsamen Oberflaeche den Platz.
[Activity(
    Label = "Huskety",
    Theme = "@style/Theme.AppCompat.NoActionBar",
    MainLauncher = true,
    LaunchMode = LaunchMode.SingleTop,
    WindowSoftInputMode = SoftInput.AdjustResize,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        ForegroundActivity.Set(this);
        // Nach dem Wiederherstellen (savedInstanceState) wurde die Aufgabe schon einmal geoeffnet.
        if (savedInstanceState is null)
        {
            OpenFrom(Intent);
        }
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        OpenFrom(intent);
    }

    protected override void OnDestroy()
    {
        ForegroundActivity.Clear(this);
        base.OnDestroy();
    }

    private static void OpenFrom(Intent? intent)
    {
        if (NotificationIntents.OpenTargetOf(intent) is { } target)
        {
            App.OpenTask(target.ListId, target.TaskId);
        }
    }
}
