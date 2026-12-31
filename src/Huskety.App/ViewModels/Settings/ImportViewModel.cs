using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Import;
using Huskety.App.Resources;
using Huskety.Contracts.Export;

namespace Huskety.App.ViewModels.Settings;

/// <summary>
/// Knopf "Daten importieren" in den Einstellungen (US-702b), nur mit Konto: Dateiauswahl, Nachfrage mit den Zahlen aus der
/// Datei, dann Import auf dem Server und Abgleich. Ergebnis und Fehler erscheinen als Hinweis. Die Datei liegt nur bis zur
/// Entscheidung im Speicher.
/// </summary>
public sealed partial class ImportViewModel : ObservableObject
{
    private readonly IImportService _import;
    private readonly IImportFilePicker _picker;
    private byte[]? _pending;
    private CancellationTokenSource? _running;
    private int _accountVersion;
    private int _lastActiveVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private string _message = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private bool _isError;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isConfirming;

    [ObservableProperty]
    private string _confirmText = string.Empty;

    [ObservableProperty]
    private bool _isAvailable;

    public ImportViewModel(IImportService import, IImportFilePicker picker)
    {
        _import = import;
        _picker = picker;
        _isAvailable = import.IsAvailable;
        import.AvailabilityChanged += (_, _) => OnAvailabilityChanged();
    }

    public bool ShowSuccess => Message.Length > 0 && !IsError;

    public bool ShowError => Message.Length > 0 && IsError;

    [RelayCommand]
    private async Task ChooseFileAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        CancelImport();
        Show(string.Empty, isError: false);
        try
        {
            if (await PickAsync() is { } file)
            {
                Ask(file);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ConfirmImportAsync()
    {
        if (IsBusy || _pending is not { } file)
        {
            return;
        }

        IsBusy = true;
        CancelImport();
        using var running = new CancellationTokenSource();
        _running = running;
        var version = _accountVersion;
        try
        {
            var outcome = await _import.ImportAsync(file, running.Token);

            // Meldet sich waehrend der letzten Pruefung ein anderes Konto an, gehoert das Ergebnis nicht mehr dazu.
            // Die eigene Sperrung (Import oder Abgleich mit 401) loest selbst die Kontoaenderung aus; "abgelaufen" und
            // das Ergebnis eines erfolgreichen Imports bleiben nur gueltig, solange die Anmeldung noch abgelaufen ist
            // und kein anderes Konto angemeldet wurde.
            // Zwischendurch war ein Konto nicht abgelaufen (etwa eine neue Anmeldung): ein spaeteres "abgelaufen" ist dann
            // nicht mehr die eigene Sperrung.
            var ownExpiry = outcome.Status is ImportStatus.SessionExpired or ImportStatus.Ok
                && _import.IsSessionExpired && _lastActiveVersion <= version;
            if (version == _accountVersion || ownExpiry)
            {
                ShowOutcome(outcome);
            }
        }
        catch (OperationCanceledException)
        {
            // Abgemeldet waehrend des Imports: keine Meldung zu einem Konto, das nicht mehr da ist.
        }
        catch (Exception) when (version == _accountVersion)
        {
            // Token-Speicher oder lokaler Abgleich nicht lesbar: der Hinweis statt eines Absturzes.
            Show(Strings.ImportFailed, isError: true);
        }
        catch (Exception)
        {
            // Anderes Konto angemeldet: der Fehler gehoert zum vorherigen Konto.
        }
        finally
        {
            _running = null;
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void CancelImport()
    {
        _pending = null;
        IsConfirming = false;
        ConfirmText = string.Empty;
    }

    private async Task<byte[]?> PickAsync()
    {
        try
        {
            return await _picker.PickAsync(ExportFormat.MaxImportBytes, CancellationToken.None);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Dateiauswahl nicht verfuegbar oder Datei nicht lesbar.
            Show(Strings.ImportReadFailed, isError: true);
            return null;
        }
    }

    private void Ask(byte[] file)
    {
        var preview = _import.Preview(file);
        if (preview.Status != ImportStatus.Ok)
        {
            Show(ImportTexts.MessageFor(preview.Status), isError: true);
            return;
        }

        _pending = file;
        ConfirmText = Strings.Format(nameof(Strings.ImportConfirmText), preview.Lists, preview.Tasks);
        IsConfirming = true;
    }

    private void ShowOutcome(ImportOutcome outcome)
    {
        if (outcome.Status != ImportStatus.AccountChanged)
        {
            var counts = outcome.Counts;
            var success = outcome.Status == ImportStatus.Ok && counts is not null;
            Show(success ? ImportTexts.SuccessText(counts!) : ImportTexts.MessageFor(outcome.Status), isError: !success);
        }
    }

    private void OnAvailabilityChanged()
    {
        IsAvailable = _import.IsAvailable;
        _accountVersion++;
        if (!_import.IsSessionExpired)
        {
            _lastActiveVersion = _accountVersion;
        }

        // Jede Kontoaenderung (auch Sitzung abgelaufen und anderes Konto angemeldet) verwirft Nachfrage und alte Meldung:
        // beide gehoeren zum vorherigen Konto.
        CancelImport();
        Show(string.Empty, isError: false);
        if (!IsAvailable)
        {
            _running?.Cancel();
        }
    }

    private void Show(string text, bool isError)
    {
        IsError = isError;
        Message = text;
    }
}
