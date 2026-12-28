namespace Huskety.App.Application.Sync;

/// <summary>
/// US-409: Bei der ersten Anmeldung eines Kontos wartet der Abgleich, bis der Nutzer gewaehlt hat, was mit den lokalen
/// Eintraegen geschieht. Bis dahin wird weder gesendet noch abgeholt, damit nichts ungewollt vermischt wird.
/// </summary>
internal sealed partial class SyncService
{
    public Task AdoptLocalAsync(CancellationToken cancellationToken) =>
        DecideAsync((key, token) => _store.AdoptLocalAsync(key, token), cancellationToken);

    public Task DiscardLocalAsync(CancellationToken cancellationToken) =>
        DecideAsync(
            async (key, token) =>
            {
                await _store.DiscardLocalAsync(key, token);
                RemoteChangesApplied?.Invoke(this, EventArgs.Empty);
            },
            cancellationToken);

    /// <summary>Speichert die Wahl unter der Sperre des Abgleichs (kein Lauf dazwischen) und gleicht danach ab.</summary>
    private async Task DecideAsync(Func<string, CancellationToken, Task> decide, CancellationToken cancellationToken)
    {
        if (await _credentials.GetAsync(cancellationToken) is not { } credentials)
        {
            return;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            await decide(credentials.Key, cancellationToken);
            Update(_status with { LocalTasks = null });
        }
        finally
        {
            _gate.Release();
        }

        await SyncNowAsync(cancellationToken);
    }

    /// <summary>Steht die Wahl noch aus, meldet der Zustand die Zahl der lokalen Aufgaben und der Lauf endet hier.</summary>
    private async Task<bool> AwaitsChoiceAsync(SyncCredentials credentials, CancellationToken cancellationToken)
    {
        var count = await _store.CountUndecidedAsync(credentials.Key, cancellationToken);
        if (count is null)
        {
            return false;
        }

        var waiting = _status with { State = SyncState.Pending, IsSyncing = false, Error = SyncErrorKind.None, LocalTasks = count };
        if (waiting != _status)
        {
            Update(waiting);
        }

        return true;
    }
}
