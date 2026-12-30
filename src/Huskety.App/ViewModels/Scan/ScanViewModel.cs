using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Scan;
using Huskety.App.Application.Tasks;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Scan;

/// <summary>
/// Zettel scannen (US-603c): prueft zuerst, ob ein Scan moeglich ist, holt dann ein Foto (Kamera oder Bildauswahl), sendet
/// es und zeigt die Vorschlaege in der Pruefansicht (US-604). Gespeichert wird erst mit "Uebernehmen"; das Foto wird nach
/// dem Senden immer geleert und aus dem Cache entfernt, auch bei Fehler oder Abbruch.
/// </summary>
public sealed partial class ScanViewModel(IScanService scan, IScanPhotoSource photos, ITaskService tasks) : ObservableObject, IDisposable
{
    private readonly CancellationTokenSource _lifetime = new();

    /// <summary>Der laufende Schritt (Pruefen oder Senden); "Abbrechen" bricht ihn ab.</summary>
    private CancellationTokenSource? _running;

    /// <summary>Wahr von der Pruefung bis zum Ergebnis, auch solange Kamera oder Auswahl offen sind; verhindert Doppelstarts.</summary>
    private bool _working;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowChoices), nameof(ShowRetry))]
    private bool _isBusy;

    [ObservableProperty]
    private string _busyText = string.Empty;

    /// <summary>Die Pruefung war erfolgreich: Kamera und Bildauswahl stehen bereit.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowChoices), nameof(ShowRetry))]
    private bool _isReady;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowHint), nameof(ShowError))]
    private string _message = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowHint), nameof(ShowError))]
    private bool _isError;

    public string Title { get; } = Strings.ScanTitle;

    public ObservableCollection<ScanSuggestionItemViewModel> Suggestions { get; } = [];

    public bool HasSuggestions => Suggestions.Count > 0;

    public bool CanTakePhoto => photos.CanTakePhoto;

    /// <summary>Kamera und Auswahl fehlen, solange die Pruefansicht oder "Nichts erkannt" offen ist.</summary>
    public bool ShowChoices => IsReady && !IsBusy && !HasSuggestions && !NothingFound;

    /// <summary>Nach einem Hinweis oder einer abgebrochenen Pruefung: erneut pruefen, etwa wenn die Verbindung wieder da ist.</summary>
    public bool ShowRetry => !IsReady && !IsBusy;

    public bool ShowHint => Message.Length > 0 && !IsError;

    public bool ShowError => Message.Length > 0 && IsError;

    /// <summary>Wird ausgeloest, wenn der Nutzer den Scan startet; das Hauptfenster zeigt dann die Seite.</summary>
    public event Action? SelectRequested;

    public void Dispose() => _lifetime.Cancel();

    /// <summary>Wer die Seite verlaesst, bricht einen laufenden Schritt ab.</summary>
    partial void OnIsSelectedChanged(bool value)
    {
        if (!value)
        {
            Cancel();
        }
    }

    /// <summary>
    /// Oeffnet die Seite und prueft; ohne Kamera (Desktop) folgt gleich die Dateiauswahl. Eine offene Pruefansicht bleibt
    /// stehen, damit beim Zurueckkehren keine Vorschlaege verloren gehen.
    /// </summary>
    [RelayCommand]
    private Task StartAsync()
    {
        SelectRequested?.Invoke();
        if (HasSuggestions)
        {
            return Task.CompletedTask;
        }

        return GuardAsync(async () =>
        {
            if (await CheckAsync() && !CanTakePhoto)
            {
                await ScanFromAsync(photos.PickImageAsync);
            }
        });
    }

    [RelayCommand]
    private Task TakePhotoAsync() => GuardAsync(() => ScanFromAsync(photos.TakePhotoAsync));

    [RelayCommand]
    private Task PickImageAsync() => GuardAsync(() => ScanFromAsync(photos.PickImageAsync));

    [RelayCommand]
    private void Cancel() => _running?.Cancel();

    private async Task GuardAsync(Func<Task> flow)
    {
        if (_working)
        {
            return;
        }

        _working = true;
        try
        {
            await flow();
        }
        finally
        {
            _working = false;
        }
    }

    private async Task<bool> CheckAsync()
    {
        IsReady = false;
        ClearResult();
        var status = ScanStatus.Failed;
        if (!await RunAsync(Strings.ScanChecking, async token => status = await scan.CheckAsync(token)))
        {
            return false;
        }

        IsReady = status == ScanStatus.Success;
        if (!IsReady)
        {
            Show(ScanTexts.MessageFor(status), !ScanTexts.IsHint(status));
        }

        return IsReady;
    }

    private async Task ScanFromAsync(Func<CancellationToken, Task<ScanPhoto?>> acquire)
    {
        ClearResult();
        ScanPhoto? photo = null;
        try
        {
            photo = await AcquireAsync(acquire);
            var outcome = ScanOutcome.Failure(ScanStatus.Failed);
            if (photo is not null && await RunAsync(Strings.ScanSending, async token => outcome = await scan.ScanAsync(photo.Bytes, token)))
            {
                Apply(outcome);
            }
        }
        finally
        {
            photo?.Dispose();
        }
    }
}
