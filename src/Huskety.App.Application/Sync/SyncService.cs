using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;

namespace Huskety.App.Application.Sync;

internal sealed partial class SyncService : ISyncService, IDisposable
{
    private readonly ISyncCredentials _credentials;
    private readonly ISyncApi _api;
    private readonly ISyncStore _store;
    private readonly IDeviceIdProvider _devices;
    private readonly IAccountService _account;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile SyncStatus _status = SyncStatus.Initial;
    private volatile bool _hadAccount;
    private int _requested;

    /// <summary>Hat der laufende Abgleich Aenderungen anderer Geraete uebernommen? Nur unter <see cref="_gate"/> benutzt.</summary>
    private bool _remoteChanged;

    public SyncService(
        ISyncCredentials credentials,
        ISyncApi api,
        ISyncStore store,
        IDeviceIdProvider devices,
        IAccountService account,
        TimeProvider time)
    {
        _credentials = credentials;
        _api = api;
        _store = store;
        _devices = devices;
        _account = account;
        _time = time;
        _hadAccount = account.State != AccountState.LocalOnly;
        _account.StateChanged += OnAccountChanged;
    }

    public event EventHandler? StatusChanged;

    public event EventHandler<IReadOnlyList<SyncRejection>>? Discarded;

    public event EventHandler? RemoteChangesApplied;

    public SyncStatus Status => _status;

    public async Task SyncNowAsync(CancellationToken cancellationToken)
    {
        // Wer den Abgleich nicht bekommt, hinterlaesst die Anfrage: Der laufende Abgleich prueft sie nach dem Freigeben.
        Interlocked.Exchange(ref _requested, 1);
        while (Volatile.Read(ref _requested) == 1 && await _gate.WaitAsync(0, cancellationToken))
        {
            try
            {
                Interlocked.Exchange(ref _requested, 0);
                await RunGuardedAsync(cancellationToken);
            }
            finally
            {
                _gate.Release();
            }
        }
    }

    private async Task RunGuardedAsync(CancellationToken cancellationToken)
    {
        try
        {
            await RunAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Ein Speicherfehler mitten im Abgleich: Die Warteschlange ist unveraendert, der naechste Lauf sendet erneut.
            // Der Fehler wird als Zustand gemeldet, damit er den Hintergrundlauf nicht beendet.
            Update(_status with { IsSyncing = false, State = SyncState.Error, Error = SyncErrorKind.Server });
        }
        catch (OperationCanceledException)
        {
            Update(_status with { IsSyncing = false });
            throw;
        }
        finally
        {
            // Auch nach einem Fehler: Was schon uebernommen wurde, soll die Oberflaeche zeigen.
            if (_remoteChanged)
            {
                _remoteChanged = false;
                RemoteChangesApplied?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public async Task RefreshStatusAsync(CancellationToken cancellationToken)
    {
        if (_status.IsSyncing)
        {
            return;
        }

        var unsynced = (await _store.GetRejectedAsync(cancellationToken)).Count;
        var state = _status.State;
        if (state != SyncState.Error)
        {
            state = await _store.CountPendingAsync(cancellationToken) > 0 ? SyncState.Pending : SyncState.Synced;
        }

        if (state != _status.State || unsynced != _status.Unsynced)
        {
            Update(_status with { State = state, Unsynced = unsynced });
        }
    }

    public async Task<IReadOnlyList<SyncRejection>> GetUnsyncedAsync(CancellationToken cancellationToken) =>
        await _store.GetRejectedAsync(cancellationToken);

    public async Task RetryAsync(SyncRejection rejection, CancellationToken cancellationToken)
    {
        await _store.RetryAsync(rejection, cancellationToken);
        await RefreshStatusAsync(cancellationToken);
        await SyncNowAsync(cancellationToken);
    }

    public async Task DiscardAsync(SyncRejection rejection, CancellationToken cancellationToken)
    {
        await _store.DiscardAsync(rejection, cancellationToken);
        await RefreshStatusAsync(cancellationToken);
        await SyncNowAsync(cancellationToken);
    }

    public void Dispose()
    {
        _account.StateChanged -= OnAccountChanged;
        _gate.Dispose();
    }

    private void Update(SyncStatus status)
    {
        _status = status;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Geht das Konto ohne <see cref="SignOutAsync"/> verloren, vergisst der Abgleich dessen Zustand; die Daten bleiben und gehen
    /// beim naechsten Konto komplett hinaus. Nach <see cref="SignOutAsync"/> (US-410) ist schon alles geloescht.
    /// </summary>
    private void OnAccountChanged(object? sender, EventArgs e)
    {
        if (_account.State != AccountState.LocalOnly)
        {
            _hadAccount = true;
            return;
        }

        if (_hadAccount)
        {
            _hadAccount = false;
            _ = ClearAsync();
        }
    }

    private async Task ClearAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await _store.ClearAsync(CancellationToken.None);
            Update(SyncStatus.Initial);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Der Zustand des Kontos bleibt dann erhalten und wird beim naechsten Konto durch dessen Schluessel getrennt.
            Update(_status with { State = SyncState.Error, Error = SyncErrorKind.Server });
        }
        finally
        {
            _gate.Release();
        }
    }
}
