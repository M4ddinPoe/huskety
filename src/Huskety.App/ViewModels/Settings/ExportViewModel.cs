using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Export;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>
/// Knopf "Daten exportieren" in den Einstellungen (US-701b): laedt den Export (mit Konto vom Server, sonst aus SQLite) und
/// oeffnet den Speichern-Dialog mit dem Dateinamen aus US-701a. Erfolg und Fehler erscheinen als Hinweis.
/// </summary>
public sealed partial class ExportViewModel(IExportService export, IExportFileSaver saver) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private string _message = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private bool _isError;

    [ObservableProperty]
    private bool _isBusy;

    public bool ShowSuccess => Message.Length > 0 && !IsError;

    public bool ShowError => Message.Length > 0 && IsError;

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Show(string.Empty, isError: false);
        try
        {
            if (await PrepareAsync() is { } outcome)
            {
                await SaveAsync(outcome);
            }
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task<ExportOutcome?> PrepareAsync()
    {
        try
        {
            var outcome = await export.PrepareAsync(CancellationToken.None);
            if (outcome.Status == ExportStatus.Ready)
            {
                return outcome;
            }

            Show(MessageFor(outcome.Status), isError: true);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Lokale Datenbank oder Token-Speicher nicht lesbar: kein halber Export, nur der Hinweis.
            Show(Strings.ExportFailed, isError: true);
        }

        return null;
    }

    private async Task SaveAsync(ExportOutcome outcome)
    {
        try
        {
            if (await saver.SaveAsync(outcome.FileName, outcome.Content, CancellationToken.None))
            {
                Show(Strings.ExportSaved, isError: false);
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Dialog nicht verfuegbar, kein Schreibrecht, Datentraeger voll: der Nutzer waehlt einen anderen Ort.
            Show(Strings.ExportWriteFailed, isError: true);
        }
    }

    private static string MessageFor(ExportStatus status) => status switch
    {
        ExportStatus.Offline => Strings.ExportOffline,
        ExportStatus.SessionExpired => Strings.ExportSessionExpired,
        _ => Strings.ExportFailed,
    };

    private void Show(string text, bool isError)
    {
        IsError = isError;
        Message = text;
    }
}
