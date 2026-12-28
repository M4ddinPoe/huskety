using Huskety.App.Application.Sync;
using Huskety.App.Application.Tasks;

namespace Huskety.App.Application.Reminders;

internal sealed class ReminderActions(ITaskService tasks, ISyncService sync) : IReminderActions
{
    public async Task<bool> CompleteAsync(Guid taskId, Action settled, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(settled);
        try
        {
            await tasks.SetCompletedAsync(taskId, true, cancellationToken);
        }
        catch (KeyNotFoundException)
        {
            settled();
            return false;
        }

        settled();
        try
        {
            // Fehler des Abgleichs meldet der Dienst als Zustand; die Aenderung liegt schon lokal und wird spaeter gesendet.
            await sync.SyncNowAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Zeitlimit des Geraets: abgehakt ist die Aufgabe trotzdem, der naechste Abgleich sendet sie.
        }

        return true;
    }
}
