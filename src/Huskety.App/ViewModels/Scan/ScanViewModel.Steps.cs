using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Scan;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Scan;

/// <summary>Die einzelnen Schritte eines Scans: Foto holen, mit Ladezustand ausfuehren, Ergebnis zeigen.</summary>
public sealed partial class ScanViewModel
{
    private async Task<ScanPhoto?> AcquireAsync(Func<CancellationToken, Task<ScanPhoto?>> acquire)
    {
        try
        {
            return await acquire(_lifetime.Token);
        }
        catch (ScanPhotoUnavailableException)
        {
            Show(Strings.ScanNoPhotoApp, isError: true);
        }
        catch (ScanImageException exception)
        {
            var status = exception.Error == ScanImageError.TooLarge ? ScanStatus.ImageTooLarge : ScanStatus.ImageUnreadable;
            Show(ScanTexts.MessageFor(status), isError: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Show(Strings.ScanImageUnreadable, isError: true);
        }
        catch (OperationCanceledException)
        {
            // Die App wird beendet.
        }

        return null;
    }

    /// <summary>Fuehrt einen Schritt mit Ladezustand aus; falsch, wenn er abgebrochen wurde oder scheiterte (dann mit Meldung).</summary>
    private async Task<bool> RunAsync(string busyText, Func<CancellationToken, Task> work)
    {
        using var running = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token);
        _running = running;
        BusyText = busyText;
        IsBusy = true;
        try
        {
            await work(running.Token);

            // Kam die Antwort erst nach "Abbrechen", gilt der Abbruch: kein spaetes Ergebnis zeigen.
            return !running.IsCancellationRequested;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecretStoreException)
        {
            // Der Token-Speicher des Geraets ist nicht lesbar oder schreibbar.
            Show(Strings.AccountActionFailed, isError: true);
            return false;
        }
        finally
        {
            _running = null;
            IsBusy = false;
        }
    }

    private void Apply(ScanOutcome outcome)
    {
        if (outcome.Status != ScanStatus.Success)
        {
            // Ohne Konto oder KI-Zugang hilft ein neuer Versuch nicht; Kamera und Auswahl verschwinden dann.
            IsReady = outcome.Status is not (ScanStatus.LocalMode or ScanStatus.SessionExpired or ScanStatus.NotConfigured);
            Show(ScanTexts.MessageFor(outcome.Status, outcome.RetryAfter), !ScanTexts.IsHint(outcome.Status));
            return;
        }

        foreach (var suggestion in outcome.Suggestions)
        {
            Suggestions.Add(new ScanSuggestionItemViewModel(suggestion));
        }

        OnPropertyChanged(nameof(HasSuggestions));
        if (Suggestions.Count == 0)
        {
            Show(Strings.ScanNothingFound, isError: false);
        }
    }

    private void ClearResult()
    {
        Message = string.Empty;
        Suggestions.Clear();
        OnPropertyChanged(nameof(HasSuggestions));
    }

    private void Show(string text, bool isError)
    {
        IsError = isError;
        Message = text;
    }
}
