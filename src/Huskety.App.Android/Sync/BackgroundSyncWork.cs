using Android.Content;
using AndroidX.Work;
using Java.Util.Concurrent;

namespace Huskety.App.Android.Sync;

/// <summary>
/// Plant den Abgleich im Hintergrund (US-504) bei WorkManager ein: alle 15 Minuten (das Minimum von Android), nur mit Netz, ohne
/// Vordergrund-Dienst. Den genauen Zeitpunkt bestimmt Android, etwa im Ruhezustand des Geraets auch seltener.
/// </summary>
internal static class BackgroundSyncWork
{
    private const string _uniqueName = "huskety-background-sync";
    private const long _everyMinutes = 15;

    /// <summary>Bei jedem Start; ein schon eingeplanter Auftrag bleibt mit seinem Takt erhalten.</summary>
    public static void Schedule(Context context)
    {
        var constraints = new Constraints.Builder()
            .SetRequiredNetworkType(NetworkType.Connected!)
            .Build();
        var request = new PeriodicWorkRequest.Builder(Java.Lang.Class.FromType(typeof(SyncWorker)), _everyMinutes, TimeUnit.Minutes!)
            .SetConstraints(constraints)
            .Build();
        WorkManager.GetInstance(context)
            .EnqueueUniquePeriodicWork(_uniqueName, ExistingPeriodicWorkPolicy.Keep!, (PeriodicWorkRequest)request);
    }
}
