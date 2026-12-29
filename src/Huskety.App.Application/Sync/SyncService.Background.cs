namespace Huskety.App.Application.Sync;

internal sealed partial class SyncService
{
    public async Task SyncAndWaitAsync(CancellationToken cancellationToken)
    {
        // Dieselbe Sperre wie SyncNowAsync: Ein Abgleich im Vordergrund und einer im Hintergrund laufen nie gleichzeitig.
        await _gate.WaitAsync(cancellationToken);
        try
        {
            Interlocked.Exchange(ref _requested, 0);
            await RunGuardedAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }

        // Kam waehrenddessen eine Anfrage von SyncNowAsync, hat sie sich auf diesen Lauf verlassen: nachholen.
        if (Volatile.Read(ref _requested) == 1)
        {
            await SyncNowAsync(cancellationToken);
        }
    }
}
