using CommunityToolkit.Mvvm.ComponentModel;

namespace Huskety.App.ViewModels.Settings;

/// <summary>
/// Meldungen des Konto-Bereichs: Erfolge (angemeldet, Passwort geaendert) erscheinen als Hinweis mit Haken,
/// alles andere als Fehlerleiste mit kurzem Grund.
/// </summary>
public sealed partial class AccountViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private bool _isSuccess;

    public bool ShowSuccess => HasMessage && IsSuccess;

    public bool ShowError => HasMessage && !IsSuccess;

    // Jede neue Meldung gilt zuerst als Fehler; nur ReportSuccess macht sie zum Erfolg.
    partial void OnMessageChanging(string value) => IsSuccess = false;

    private void ReportSuccess(string text)
    {
        Message = text;
        IsSuccess = true;
    }
}
