using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Huskety.App.Android.Scan;

/// <summary>
/// Unsichtbare Zwischenaktivitaet fuer den Scan (US-603c): startet Kamera bzw. Photo Picker und reicht das Ergebnis an
/// <see cref="ScanIntents"/> weiter. Eine eigene, schlichte <see cref="Activity"/>, weil das Ergebnis per
/// <c>onActivityResult</c> kommt und die Avalonia-Aktivitaet das nicht nach aussen gibt.
/// </summary>
[Activity(
    Theme = "@android:style/Theme.Translucent.NoTitleBar",
    Exported = false,
    ExcludeFromRecents = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class ScanActivity : Activity
{
    private const int _requestCode = 6031;
    private bool _completed;

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Nach dem Wiederherstellen laeuft die Ziel-App schon; ohne Ziel gibt es nichts zu tun.
        if (savedInstanceState is not null)
        {
            return;
        }

        if (ScanIntents.Target is not { } target)
        {
            Finish();
            return;
        }

        try
        {
            StartActivityForResult(target, _requestCode);
        }
        catch (ActivityNotFoundException exception)
        {
            _completed = true;
            ScanIntents.Fail(exception);
            Finish();
        }
    }

    protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        base.OnActivityResult(requestCode, resultCode, data);
        if (requestCode == _requestCode)
        {
            _completed = true;
            ScanIntents.Complete(resultCode, data);
            Finish();
        }
    }

    protected override void OnDestroy()
    {
        // Endet die Aktivitaet ohne Ergebnis, wartet sonst niemand mehr darauf.
        if (IsFinishing && !_completed)
        {
            ScanIntents.Complete(Result.Canceled, null);
        }

        base.OnDestroy();
    }
}
