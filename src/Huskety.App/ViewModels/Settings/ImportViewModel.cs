using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Import;
using Huskety.App.Resources;
using Huskety.Contracts.Export;

namespace Huskety.App.ViewModels.Settings;

/// <summary>
/// Knopf "Daten importieren" in den Einstellungen: Dateiauswahl, Nachfrage mit den Zahlen aus der Datei, dann Import. Mit Konto
/// (US-702b) auf dem Server mit anschliessendem Abgleich, im lokalen Modus (US-702c) direkt in SQLite. Ergebnis und Fehler
/// erscheinen als Hinweis. Die Datei liegt nur bis zur Entscheidung im Speicher.
/// </summary>
public sealed partial class ImportViewModel : ObservableObject
{
    private readonly IImportService _import;
    private readonly IImportFilePicker _picker;
    private byte[]? _pending;
    private CancellationTokenSource? _running;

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

    public ImportViewModel(IImportService import, IImportFilePicker picker)
    {
        _import = import;
        _picker = picker;
        import.AccountChanged += (_, _) => OnAccountChanged();
    }

    /// <summary>Nach einem lokalen Import (auf dem UI-Thread): Die Ansichten laden die neuen Eintraege.</summary>
    public event Action? DataImported;

    /// <summary>Kurze Erklaerung: mit Konto "in dein Konto", im lokalen Modus "auf diesem Geraet".</summary>
    public string IntroText => ImportTexts.IntroText(_import.IsLocal);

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
        var version = _accountVersion;
        try
        {
            // Wechselte waehrend der Dateiauswahl das Konto, gehoert die Datei zum vorherigen Konto und wird verworfen.
            if (await PickAsync() is { } file && version == _accountVersion)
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
        var local = _import.IsLocal;
        try
        {
            var outcome = await _import.ImportAsync(file, running.Token);
            if (local && outcome.Status == ImportStatus.Ok)
            {
                // Gespeichert ist es auch dann, wenn inzwischen ein Konto angemeldet wurde: die Ansichten zeigen es.
                DataImported?.Invoke();
            }

            if (version == _accountVersion || IsOwnExpiry(outcome, version))
            {
                ShowOutcome(outcome, local);
            }
        }
        catch (OperationCanceledException)
        {
            // Abgemeldet waehrend des Imports: keine Meldung zu einem Konto, das nicht mehr da ist.
        }
        catch (Exception) when (version == _accountVersion)
        {
            // Token-Speicher, lokaler Abgleich oder SQLite nicht lesbar: der Hinweis statt eines Absturzes.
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
            Show(ImportTexts.MessageFor(preview.Status, _import.IsLocal), isError: true);
            return;
        }

        _pending = file;
        ConfirmText = ImportTexts.ConfirmText(preview, _import.IsLocal);
        IsConfirming = true;
    }

    private void ShowOutcome(ImportOutcome outcome, bool local)
    {
        if (outcome.Status != ImportStatus.AccountChanged)
        {
            var counts = outcome.Counts;
            var success = outcome.Status == ImportStatus.Ok && counts is not null;
            Show(success ? ImportTexts.SuccessText(counts!) : ImportTexts.MessageFor(outcome.Status, local), isError: !success);
        }
    }

    private void Show(string text, bool isError)
    {
        IsError = isError;
        Message = text;
    }
}
