using Huskety.App.Application.Import;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Kontowechsel waehrend Dateiauswahl, Nachfrage oder Import (US-702b): Meldungen und Dateien des vorherigen Kontos verfallen.</summary>
public sealed partial class ImportViewModel
{
    private int _accountVersion;
    private int _lastActiveVersion;

    /// <summary>
    /// Ein anderes Konto macht das Ergebnis ungueltig. Die eigene Sperrung (401) loest selbst die Kontoaenderung aus:
    /// "abgelaufen" und ein erfolgreicher Import gelten nur, solange die Anmeldung abgelaufen ist und zwischendurch
    /// kein Konto aktiv war (etwa durch eine neue Anmeldung).
    /// </summary>
    private bool IsOwnExpiry(ImportOutcome outcome, int version) =>
        outcome.Status is ImportStatus.SessionExpired or ImportStatus.Ok
        && _import.IsSessionExpired && _lastActiveVersion <= version;

    private void OnAccountChanged()
    {
        OnPropertyChanged(nameof(IntroText));
        _accountVersion++;
        if (!_import.IsSessionExpired)
        {
            _lastActiveVersion = _accountVersion;
        }

        // Jede Kontoaenderung (auch Sitzung abgelaufen und anderes Konto angemeldet) verwirft Nachfrage und alte Meldung:
        // beide gehoeren zum vorherigen Konto.
        CancelImport();
        Show(string.Empty, isError: false);
        if (_import.IsLocal)
        {
            // Abgemeldet: ein laufender Import ins Konto gehoert nicht mehr zur aktuellen Anmeldung.
            _running?.Cancel();
        }
    }
}
