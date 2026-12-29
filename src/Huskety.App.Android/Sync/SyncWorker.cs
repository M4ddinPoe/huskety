using Android.Content;
using Android.Runtime;
using Android.Util;
using AndroidX.Work;
using Huskety.App.Android.Reminders;
using Huskety.App.Application.Sync;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android.Sync;

/// <summary>
/// Der Auftrag von WorkManager fuer den Abgleich im Hintergrund (US-504), eine duenne Huelle um <see cref="IBackgroundSync"/>.
/// Meldet immer Erfolg: Der naechste Lauf in 15 Minuten reicht, ein Wiederholen mit Wartezeit ist nicht gewollt. Der feste
/// Java-Name bleibt ueber Updates gleich, weil WorkManager ihn in seiner Datenbank speichert.
/// </summary>
[Register("de.huskety.app.SyncWorker")]
public sealed class SyncWorker : Worker
{
    private readonly CancellationTokenSource _stopped = new();

    public SyncWorker(Context context, WorkerParameters workerParams)
        : base(context, workerParams)
    {
    }

    public override Result DoWork()
    {
        // Die Dienste baut AndroidApp beim Start des Prozesses, auch wenn WorkManager ihn ohne Oberflaeche startet.
        if (AppServices.Provider?.GetService<IBackgroundSync>() is not { } sync)
        {
            return Success();
        }

        try
        {
            sync.RunAsync(_stopped.Token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            Log.Info(ReceiverWork.LogTag, "Hintergrundabgleich: vom System abgebrochen.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nur die Art des Fehlers, nie Inhalte (etwa ein Lesefehler beim Neuplanen).
            Log.Warn(ReceiverWork.LogTag, "Hintergrundabgleich fehlgeschlagen: " + exception.GetType().Name);
        }

        return Success();
    }

    /// <summary>Android beendet den Auftrag (Netz weg, Zeitlimit): Der laufende Abgleich wird abgebrochen.</summary>
    public override void OnStopped()
    {
        _stopped.Cancel();
        base.OnStopped();
    }

    private static Result Success() =>
        Result.InvokeSuccess() ?? throw new InvalidOperationException("WorkManager lieferte kein Ergebnis.");

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _stopped.Dispose();
        }

        base.Dispose(disposing);
    }
}
