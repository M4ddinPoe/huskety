using Huskety.Domain.Sync;
using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Status;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

internal sealed class SyncMaintenanceUseCase(
    ISyncStore sync, INoteVersionStore noteVersions, IMaintenanceRunLog runs, TimeProvider time) : ISyncMaintenanceUseCase
{
    private const int _batchSize = 500;
    private const int _accountBatchSize = 20;
    private static readonly TimeSpan _trashRetention = TimeSpan.FromDays(30);
    private static readonly TimeSpan _tombstoneRetention = TimeSpan.FromDays(90);
    private static readonly TimeSpan _changeIdRetention = TimeSpan.FromDays(30);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        try
        {
            await CleanUpAsync(cancellationToken);
            runs.Record(new MaintenanceRun(time.GetUtcNow(), Succeeded: true, ErrorKind: null));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Nur die Fehlerart, damit die Statusseite keine Inhalte aus Fehlermeldungen zeigt.
            runs.Record(new MaintenanceRun(time.GetUtcNow(), Succeeded: false, exception.GetType().Name));
            throw;
        }
    }

    private async Task CleanUpAsync(CancellationToken cancellationToken)
    {
        var now = time.StorageNow();
        int removed;
        do
        {
            removed = await sync.PurgeDeletedAsync(now - _trashRetention, now, _batchSize, cancellationToken);
        }
        while (removed > 0);

        // Aufgehobene Notizfassungen: 30 Tage ab dem Aufheben. Die Fassungen entfernter Aufgaben gingen schon mit ihnen.
        int expired;
        do
        {
            expired = await noteVersions.ExpireAsync(now - NoteVersion.Retention, now, _batchSize, cancellationToken);
        }
        while (expired > 0);

        int pruned;
        do
        {
            pruned = await sync.PruneTombstonesAsync(now - _tombstoneRetention, _accountBatchSize, cancellationToken);
        }
        while (pruned > 0);

        await sync.ForgetChangesAsync(now - _changeIdRetention, cancellationToken);
    }
}
