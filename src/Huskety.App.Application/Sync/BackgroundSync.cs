using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;

namespace Huskety.App.Application.Sync;

internal sealed class BackgroundSync(
    ISyncCredentials credentials, ISyncService sync, IReminderAlarms alarms, IBackgroundSyncLog log) : IBackgroundSync
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        await SyncIfSignedInAsync(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        await alarms.RescheduleAsync(cancellationToken);
        log.Info("Hintergrundabgleich: Alarme neu geplant.");
    }

    private async Task SyncIfSignedInAsync(CancellationToken cancellationToken)
    {
        try
        {
            // Die Zugangsdaten kommen direkt aus dem Speicher: Ohne Oberflaeche ist das Konto sonst noch nicht gelesen.
            if (await credentials.GetAsync(cancellationToken) is null)
            {
                log.Info("Hintergrundabgleich: kein Konto, nur neu planen.");
                return;
            }

            await sync.SyncAndWaitAsync(cancellationToken);
            var status = sync.Status;
            if (status.State == SyncState.Error)
            {
                log.Warn("Hintergrundabgleich fehlgeschlagen: " + status.Error);
                return;
            }

            log.Info("Hintergrundabgleich abgeschlossen.");
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nur die Art des Fehlers, nie Inhalte; der naechste Lauf in 15 Minuten versucht es erneut.
            log.Warn("Hintergrundabgleich fehlgeschlagen: " + exception.GetType().Name);
        }
    }
}
