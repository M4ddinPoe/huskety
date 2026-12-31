using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;

namespace Huskety.App.Application.Import;

internal sealed class ImportService(
    IAccountService account,
    ISyncCredentials credentials,
    IImportApi api,
    ISyncService sync) : IImportService
{
    public bool IsAvailable => account.State != AccountState.LocalOnly;

    public event EventHandler? AvailabilityChanged
    {
        add => account.StateChanged += value;
        remove => account.StateChanged -= value;
    }

    public ImportPreview Preview(ReadOnlyMemory<byte> file) => ImportFilePreview.Read(file);

    public async Task<ImportOutcome> ImportAsync(ReadOnlyMemory<byte> file, CancellationToken cancellationToken)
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
        if (!await IsSameAccountAsync(access.Key, cancellationToken))
        {
            // Waehrend des Requests abgemeldet oder anderes Konto: die Antwort gehoert nicht mehr zur aktuellen Anmeldung.
            return new ImportOutcome(ImportStatus.AccountChanged, null);
        }

        if (result.IsSuccess && result.Value is { } counts)
        {
            // Holt die importierten Eintraege sofort ab. Fehler des Abgleichs meldet die Sync-Anzeige; der Import ist dann
            // schon vollstaendig auf dem Server gespeichert, der naechste Abgleich holt die Eintraege nach.
            await sync.SyncNowAsync(cancellationToken);
            return await IsSameAccountAsync(access.Key, cancellationToken)
                ? new ImportOutcome(ImportStatus.Ok, counts)
                : new ImportOutcome(ImportStatus.AccountChanged, null);
        }

        if (result.Failure == ApiFailure.Unauthorized)
        {
            // Nur das Konto sperren, mit dem der Import gestartet wurde; ein inzwischen angemeldetes bleibt unberuehrt.
            // Nach der Sperrung darf kein Konto angemeldet sein; sonst gehoert "abgelaufen" nicht zur aktuellen Anmeldung.
            if (!await credentials.ExpireAsync(access.Key, cancellationToken)
                || await credentials.GetAsync(cancellationToken) is not null)
            {
                return new ImportOutcome(ImportStatus.AccountChanged, null);
            }
        }

        return new ImportOutcome(StatusOf(result.Failure), null);
    }

    private async Task<bool> IsSameAccountAsync(string key, CancellationToken cancellationToken) =>
        await credentials.GetAsync(cancellationToken) is { } current && current.Key == key;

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
