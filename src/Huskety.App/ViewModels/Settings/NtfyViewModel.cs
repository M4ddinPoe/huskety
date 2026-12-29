using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ntfy;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>
/// Bereich "Benachrichtigungen" in den Einstellungen (US-503c): ntfy-Server, Topic, Token und "Titel ausblenden", dazu eine
/// Testnachricht. Die Anbindung liegt nur auf dem Server, deshalb gibt es den Bereich nur bei angemeldetem Konto.
/// </summary>
public sealed partial class NtfyViewModel(INtfyService ntfy, bool showBackgroundSyncHint = false) : ObservableObject, IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>Zaehlt die Aktionen des Nutzers; ein Laden, das erst danach endet, ueberschreibt ihr Ergebnis nicht.</summary>
    private int _generation;

    [ObservableProperty]
    private string _serverUrl = string.Empty;

    [ObservableProperty]
    private string _topic = string.Empty;

    /// <summary>Nur zum Setzen eines neuen Tokens; das gespeicherte kommt nie zurueck.</summary>
    [ObservableProperty]
    private string _token = string.Empty;

    [ObservableProperty]
    private bool _hideTitle;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TokenHint))]
    private bool _hasToken;

    [ObservableProperty]
    private bool _isConfigured;

    [ObservableProperty]
    private string _serverPlaceholder = Strings.NtfyServerPlaceholder;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLastError))]
    private string _lastErrorText = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private string _message = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private bool _isError;

    [ObservableProperty]
    private bool _isBusy;

    /// <summary>Nur Android gleicht im Hintergrund ab (US-504): Der Hinweis erklaert, dass Android den Zeitpunkt bestimmt.</summary>
    public bool ShowBackgroundSyncHint => showBackgroundSyncHint;

    public string TokenHint => HasToken ? Strings.NtfyTokenStored : Strings.NtfyTokenOptional;

    public bool HasLastError => LastErrorText.Length > 0;

    public bool ShowSuccess => Message.Length > 0 && !IsError;

    public bool ShowError => Message.Length > 0 && IsError;

    public void Dispose() => _cancellation.Cancel();

    /// <summary>Liest die gespeicherte Anbindung. Ohne Anbindung bleibt das Formular leer, ohne Meldung.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var generation = _generation;
        var result = await ntfy.LoadAsync(cancellationToken);
        if (generation != _generation)
        {
            return;
        }

        Apply(result.Settings);
        if (result.Status is not (NtfyStatus.Success or NtfyStatus.NotConfigured))
        {
            Show(result.Status);
        }
    }

    /// <summary>Vergisst alles (Abmelden).</summary>
    public void Clear()
    {
        _generation++;
        Apply(null);
        Message = string.Empty;
    }

    [RelayCommand]
    private Task SaveAsync() => RunAsync(async token =>
    {
        var result = await ntfy.SaveAsync(Input(), token);
        Finish(result, Strings.NtfySaved);
    });

    [RelayCommand]
    private Task TestAsync() => RunAsync(async token =>
    {
        var result = await ntfy.TestAsync(Input(), token);
        Finish(result, Strings.NtfyTestSent);
    });

    [RelayCommand]
    private Task RemoveTokenAsync() => RunAsync(async token =>
    {
        var result = await ntfy.SaveAsync(Input() with { RemoveToken = true }, token);
        Finish(result, Strings.NtfyTokenRemoved);
    });

    [RelayCommand]
    private Task DeleteAsync() => RunAsync(async token =>
    {
        var status = await ntfy.DeleteAsync(token);
        if (status == NtfyStatus.Success)
        {
            Apply(null);
            Show(Strings.NtfyDeleted, isError: false);
            return;
        }

        Show(status);
    });

    private NtfyInput Input() => new(ServerUrl, Topic, Token, HideTitle);

    private void Finish(NtfyResult result, string success)
    {
        if (result.Settings is { } settings)
        {
            Apply(settings);
        }

        if (result.Status == NtfyStatus.Success)
        {
            Show(success, isError: false);
            return;
        }

        Show(result.Status);
    }

    private void Apply(NtfySettingsDto? settings)
    {
        ServerUrl = settings?.ServerUrl ?? string.Empty;
        Topic = settings?.Topic ?? string.Empty;
        Token = string.Empty;
        HideTitle = settings?.HideTitle ?? false;
        HasToken = settings?.HasToken ?? false;
        IsConfigured = settings is not null;
        ServerPlaceholder = settings?.EffectiveServerUrl is { } effective && settings.ServerUrl.Length == 0
            ? Strings.Format(nameof(Strings.NtfyServerDefault), effective)
            : Strings.NtfyServerPlaceholder;
        LastErrorText = settings?.LastError is { } error
            ? Strings.Format(nameof(Strings.NtfyLastError), NtfyTexts.MessageFor(error))
            : string.Empty;
    }

    private void Show(NtfyStatus status) => Show(NtfyTexts.MessageFor(status), isError: true);

    private void Show(string text, bool isError)
    {
        IsError = isError;
        Message = text;
    }

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        _generation++;
        try
        {
            await action(_cancellation.Token);
        }
        catch (OperationCanceledException)
        {
            // Die App wird beendet: nichts anzeigen.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or SecretStoreException)
        {
            // Der Token-Speicher des Geraets ist nicht lesbar oder schreibbar (etwa beim Ablauf der Anmeldung).
            Show(Strings.AccountActionFailed, isError: true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
