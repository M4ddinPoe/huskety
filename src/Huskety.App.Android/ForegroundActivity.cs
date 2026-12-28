using Android.App;

namespace Huskety.App.Android;

/// <summary>
/// Die Aktivitaet der App, solange es eine gibt; fuer Rueckfragen des Systems wie Berechtigungen. Gesetzt wird sie im
/// UI-Thread, gelesen von ueberall; Aufrufe an ihr gehen ueber <c>RunOnUiThread</c>.
/// </summary>
internal static class ForegroundActivity
{
    private static WeakReference<Activity>? _current;

    public static Activity? Current => _current is not null && _current.TryGetTarget(out var activity) ? activity : null;

    public static void Set(Activity activity) => _current = new WeakReference<Activity>(activity);

    public static void Clear(Activity activity)
    {
        if (ReferenceEquals(Current, activity))
        {
            _current = null;
        }
    }
}
