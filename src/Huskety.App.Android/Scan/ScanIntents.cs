using Android.App;
using Android.Content;
using Huskety.App.Application.Abstractions;

namespace Huskety.App.Android.Scan;

/// <summary>
/// Startet die Kamera- bzw. Auswahl-App ueber <see cref="ScanActivity"/> und wartet auf ihr Ergebnis. Es laeuft hoechstens
/// eine Anfrage; eine neue beendet eine offene als abgebrochen. Aufrufe kommen vom UI-Thread.
/// </summary>
internal static class ScanIntents
{
    private static TaskCompletionSource<ScanIntentResult>? _pending;

    /// <summary>Die Absicht, die <see cref="ScanActivity"/> beim Start ausfuehrt.</summary>
    public static Intent? Target { get; private set; }

    /// <exception cref="ScanPhotoUnavailableException">Es gibt keine Aktivitaet, von der aus gestartet werden kann.</exception>
    public static Task<ScanIntentResult> StartAsync(Intent target)
    {
        if (ForegroundActivity.Current is not { } activity)
        {
            throw new ScanPhotoUnavailableException();
        }

        Complete(Result.Canceled, null);
        var pending = new TaskCompletionSource<ScanIntentResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending = pending;
        Target = target;
        activity.StartActivity(new Intent(activity, typeof(ScanActivity)));
        return pending.Task;
    }

    /// <summary>Die Ziel-App fehlt: die offene Anfrage endet mit <see cref="ScanPhotoUnavailableException"/>.</summary>
    public static void Fail(Exception inner)
    {
        var pending = Take();
        pending?.TrySetException(new ScanPhotoUnavailableException(inner));
    }

    public static void Complete(Result resultCode, Intent? data)
    {
        var pending = Take();
        pending?.TrySetResult(new ScanIntentResult(resultCode, data));
    }

    private static TaskCompletionSource<ScanIntentResult>? Take()
    {
        var pending = _pending;
        _pending = null;
        Target = null;
        return pending;
    }
}
