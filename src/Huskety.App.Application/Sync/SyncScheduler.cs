using System.Net.NetworkInformation;
using Huskety.App.Application.Account;

namespace Huskety.App.Application.Sync;

/// <summary>
/// Stoesst den Abgleich an: beim Start, nach der Rueckkehr der Verbindung, nach der Anmeldung, bei ausstehenden Aenderungen
/// und danach regelmaessig, um Aenderungen anderer Geraete abzuholen. Laeuft im Hintergrund, die Oberflaeche wartet nie darauf.
/// </summary>
internal sealed class SyncScheduler : ISyncScheduler, IDisposable
{
    private static readonly TimeSpan _tick = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan _pullEvery = TimeSpan.FromMinutes(5);

    private readonly ISyncService _sync;
    private readonly IAccountService _account;
    private readonly TimeProvider _time;
    private readonly CancellationTokenSource _cancellation = new();
    private ITimer? _timer;
    private DateTimeOffset _lastRun = DateTimeOffset.MinValue;

    public SyncScheduler(ISyncService sync, IAccountService account, TimeProvider time)
    {
        _sync = sync;
        _account = account;
        _time = time;
    }

    public void Start()
    {
        if (_timer is not null)
        {
            return;
        }

        _timer = _time.CreateTimer(_ => _ = RunAsync(false), null, _tick, _tick);
        NetworkChange.NetworkAvailabilityChanged += OnNetworkChanged;
        _account.StateChanged += OnAccountChanged;
        _ = RunAsync(true);
    }

    public void Dispose()
    {
        NetworkChange.NetworkAvailabilityChanged -= OnNetworkChanged;
        _account.StateChanged -= OnAccountChanged;
        _timer?.Dispose();
        _cancellation.Cancel();
        _cancellation.Dispose();
    }

    private void OnNetworkChanged(object? sender, NetworkAvailabilityEventArgs e)
    {
        if (e.IsAvailable)
        {
            _ = RunAsync(true);
        }
    }

    private void OnAccountChanged(object? sender, EventArgs e)
    {
        if (_account.State == AccountState.SignedIn)
        {
            _ = RunAsync(true);
        }
    }

    /// <summary>Ein Lauf: gleicht ab, wenn es etwas zu senden gibt, ein Fehler offen ist oder die Abholzeit erreicht ist (oder <paramref name="force"/>).</summary>
    private async Task RunAsync(bool force)
    {
        try
        {
            var token = _cancellation.Token;
            await _sync.RefreshStatusAsync(token);
            if (force || IsDue())
            {
                _lastRun = _time.GetUtcNow();
                await _sync.SyncNowAsync(token);
            }
        }
        catch (OperationCanceledException)
        {
            // App-Ende.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lesefehler der lokalen Datenbank beim Aktualisieren des Zustands: der naechste Lauf versucht es erneut.
            // Fehler des Abgleichs selbst meldet SyncService als Zustand.
        }
    }

    private bool IsDue() =>
        _sync.Status.State != SyncState.Synced || _time.GetUtcNow() - _lastRun >= _pullEvery;
}
