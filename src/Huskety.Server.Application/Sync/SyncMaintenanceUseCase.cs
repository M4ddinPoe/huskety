using Huskety.Server.Application.Abstractions;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

internal sealed class SyncMaintenanceUseCase(ISyncStore sync, TimeProvider time) : ISyncMaintenanceUseCase
{
    private const int _batchSize = 500;
    private static readonly TimeSpan _trashRetention = TimeSpan.FromDays(30);
    private static readonly TimeSpan _tombstoneRetention = TimeSpan.FromDays(90);
    private static readonly TimeSpan _changeIdRetention = TimeSpan.FromDays(30);

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var now = time.StorageNow();
        int removed;
        do
        {
            removed = await sync.PurgeDeletedAsync(now - _trashRetention, now, _batchSize, cancellationToken);
        }
        while (removed > 0);

        await sync.PruneTombstonesAsync(now - _tombstoneRetention, cancellationToken);
        await sync.ForgetChangesAsync(now - _changeIdRetention, cancellationToken);
    }
}
