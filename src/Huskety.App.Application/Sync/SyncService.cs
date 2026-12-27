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

    public event EventHandler<IReadOnlyList<SyncRejection>>? Rejected;

    public SyncStatus Status => _status;

    public async Task SyncNowAsync(CancellationToken cancellationToken)
    {
        if (!await _gate.WaitAsync(0, cancellationToken))
        {
            return;
        }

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
            _gate.Release();
        }
    }

    public async Task RefreshStatusAsync(CancellationToken cancellationToken)
    {
        if (_status.IsSyncing || _status.State == SyncState.Error)
        {
            return;
        }

        var pending = await _store.CountPendingAsync(cancellationToken) > 0;
        var state = pending ? SyncState.Pending : SyncState.Synced;
        if (state != _status.State)
        {
            Update(_status with { State = state });
        }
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

    /// <summary>Beim Abmelden vergisst der Abgleich den Zustand des Kontos; die Daten bleiben und gehen beim naechsten Konto komplett hinaus.</summary>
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
