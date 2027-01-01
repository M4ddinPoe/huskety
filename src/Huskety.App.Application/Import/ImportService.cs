using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;

namespace Huskety.App.Application.Import;

internal sealed class ImportService(
    IAccountService account,
    ISyncCredentials credentials,
    IImportApi api,
    ISyncService sync,
    LocalImportService local) : IImportService
{
    public bool IsLocal => account.State == AccountState.LocalOnly;

    public bool IsSessionExpired => account.State == AccountState.SessionExpired;

    public event EventHandler? AccountChanged
    {
        add => account.StateChanged += value;
        remove => account.StateChanged -= value;
    }

    public ImportPreview Preview(ReadOnlyMemory<byte> file) => ImportFilePreview.Read(file);

    public async Task<ImportOutcome> ImportAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken) =>
        IsLocal ? await local.ImportAsync(file, cancellationToken) : await ImportToAccountAsync(file, cancellationToken);

    private async Task<ImportOutcome> ImportToAccountAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken)
    {
        var changed = false;
        void OnChanged(object? sender, EventArgs e) => changed = true;
        SyncCredentials? access;
        account.StateChanged += OnChanged;
        try
        {
            access = account.State == AccountState.SignedIn ? await credentials.GetAsync(cancellationToken) : null;
        }
        finally
        {
            account.StateChanged -= OnChanged;
        }

        if (changed)
        {
            // Konto wechselte, waehrend die Zugangsdaten gelesen wurden: sie koennen schon zu einem anderen Konto gehoeren.
            return new ImportOutcome(ImportStatus.AccountChanged, null);
        }

        if (access is null)
        {
            return new ImportOutcome(ImportStatus.SessionExpired, null);
        }

        var result = await api.ImportAsync(access.Server, access.Token, file, cancellationToken);
        if (!await StillOwnAccountAsync(access, cancellationToken))
        {
            // Waehrend des Requests abgemeldet oder anderes Konto: die Antwort gehoert nicht mehr zur aktuellen Anmeldung.
            // Hat ein paralleler Abgleich nur die eigene Sitzung gesperrt, gilt sie weiter als die eigene.
            return new ImportOutcome(ImportStatus.AccountChanged, null);
        }

        if (result.IsSuccess && result.Value is { } counts)
        {
            // Holt die importierten Eintraege sofort ab. Fehler des Abgleichs meldet die Sync-Anzeige; der Import ist dann
            // schon vollstaendig auf dem Server gespeichert, der naechste Abgleich holt die Eintraege nach.
            await sync.SyncNowAsync(cancellationToken);
            return await StillOwnAccountAsync(access, cancellationToken)
                ? new ImportOutcome(ImportStatus.Ok, counts)
                : new ImportOutcome(ImportStatus.AccountChanged, null);
        }

        if (result.Failure == ApiFailure.Unauthorized)
        {
            // Nur das Konto sperren, mit dem der Import gestartet wurde; ein inzwischen angemeldetes bleibt unberuehrt.
            // Nach der Sperrung darf kein Konto angemeldet sein; sonst gehoert "abgelaufen" nicht zur aktuellen Anmeldung.
            if (!await credentials.ExpireAsync(access, cancellationToken)
                || await credentials.GetAsync(cancellationToken) is not null)
            {
                return new ImportOutcome(ImportStatus.AccountChanged, null);
            }
        }

        return new ImportOutcome(StatusOf(result.Failure), null);
    }

    /// <summary>
    /// Nach dem Abgleich gilt das Konto weiter als das eigene, auch wenn der Abgleich selbst die Anmeldung als abgelaufen
    /// gesperrt hat (401): der Import war dann trotzdem erfolgreich, die Zahlen gehen nicht verloren.
    /// </summary>
    private async Task<bool> StillOwnAccountAsync(SyncCredentials used, CancellationToken cancellationToken) =>
        await credentials.GetAsync(cancellationToken) is { } current
            ? IsSameSession(current, used)
            : await credentials.IsCurrentAsync(used, cancellationToken);

    /// <summary>Gleiches Konto und gleiches Token: eine neue Anmeldung desselben Nutzers ist eine andere Sitzung.</summary>
    private static bool IsSameSession(SyncCredentials current, SyncCredentials used) =>
        current.Key == used.Key && current.Token == used.Token;

    private static ImportStatus StatusOf(ApiFailure failure) => failure switch
    {
        ApiFailure.Network => ImportStatus.Offline,
        ApiFailure.Unauthorized => ImportStatus.SessionExpired,
        ApiFailure.ImportInvalid or ApiFailure.Validation => ImportStatus.Invalid,
        ApiFailure.ImportVersion => ImportStatus.UnsupportedVersion,
        ApiFailure.ImportTooLarge => ImportStatus.TooLarge,
        ApiFailure.PasswordChangeRequired => ImportStatus.PasswordChangeRequired,
        ApiFailure.Timeout => ImportStatus.Failed,
        _ => ImportStatus.Failed,
    };
}
