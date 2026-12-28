using Android.Content;
using Android.Util;
using Huskety.App.Application.Reminders;
using Microsoft.Extensions.DependencyInjection;

namespace Huskety.App.Android.Reminders;

/// <summary>Fuehrt die Arbeit eines Empfaengers im Hintergrund aus; Android wartet darauf hoechstens etwa 10 Sekunden.</summary>
internal static class ReceiverWork
{
    public const string LogTag = "Huskety";

    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(9);

    /// <summary>Die Dienste baut <see cref="AndroidApp"/> beim Start des Prozesses, auch ohne Oberflaeche.</summary>
    public static IReminderAlarms? Alarms() => AppServices.Provider?.GetService<IReminderAlarms>();

    public static void Run(BroadcastReceiver.PendingResult? pending, Func<CancellationToken, Task> work) =>
        _ = RunAsync(pending, work);

    private static async Task RunAsync(BroadcastReceiver.PendingResult? pending, Func<CancellationToken, Task> work)
    {
        using var timeout = new CancellationTokenSource(_limit);
        try
        {
            await work(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            Log.Warn(LogTag, "Erinnerungsalarme: Zeitlimit erreicht.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nur die Art des Fehlers, nie Inhalte; der naechste Anstoss plant erneut.
            Log.Warn(LogTag, "Erinnerungsalarme fehlgeschlagen: " + exception.GetType().Name);
        }
        finally
        {
            pending?.Finish();
        }
    }
}
