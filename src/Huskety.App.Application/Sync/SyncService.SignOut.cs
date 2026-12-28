using Huskety.App.Application.Account;

namespace Huskety.App.Application.Sync;

/// <summary>
/// US-410: Abmelden laeuft unter der Sperre des Abgleichs, damit kein laufender Abgleich nach dem Loeschen noch Daten
/// des Kontos schreibt.
/// </summary>
internal sealed partial class SyncService : ISignOutService
{
    public async Task<int> CountUnsentAsync(CancellationToken cancellationToken) =>
        await _store.CountPendingAsync(cancellationToken) + (await _store.GetRejectedAsync(cancellationToken)).Count;

    /// <summary>
    /// Erst die Daten, dann das Token: Scheitert das Loeschen, ist noch nichts verloren und der Nutzer bleibt angemeldet.
    /// Danach wird das Konto in jedem Fall lokal vergessen (siehe <see cref="IAccountService.SignOutAsync"/>), auch ohne
    /// Verbindung; ein Fehler des Token-Speichers wird danach gemeldet.
    /// </summary>
    public async Task SignOutAsync(CancellationToken cancellationToken)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            await _store.EraseAsync(cancellationToken);
            await ForgetAccountAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ForgetAccountAsync(CancellationToken cancellationToken)
    {
        // Die Daten sind schon weg: Der Wechsel in den lokalen Modus muss nichts mehr fuer ein naechstes Konto vormerken.
        _hadAccount = false;
        try
        {
            await _account.SignOutAsync(cancellationToken);
        }
        finally
        {
            Update(SyncStatus.Initial);
            RemoteChangesApplied?.Invoke(this, EventArgs.Empty);
        }
    }
}
