using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Ai;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>
/// Bereich "KI" in den Einstellungen (US-602b): eigener Zugang mit Basis-URL, Modell und Schluessel, dazu ein Verbindungstest.
/// Der Zugang liegt nur auf dem Server, deshalb gibt es den Bereich nur bei angemeldetem Konto.
/// </summary>
public sealed partial class AiViewModel(IAiAccessService ai) : ObservableObject, IDisposable
{
    private readonly CancellationTokenSource _cancellation = new();

    /// <summary>Zaehlt die Aktionen des Nutzers; ein Laden, das erst danach endet, ueberschreibt ihr Ergebnis nicht.</summary>
    private int _generation;

    [ObservableProperty]
    private string _baseUrl = string.Empty;

    [ObservableProperty]
    private string _model = string.Empty;

    /// <summary>Nur zum Setzen eines neuen Schluessels; der gespeicherte kommt nie zurueck.</summary>
    [ObservableProperty]
    private string _apiKey = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(KeyHint))]
    private bool _hasKey;

    [ObservableProperty]
    private bool _hasOwn;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SourceText))]
    private AiSource _source;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private string _message = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuccess), nameof(ShowError))]
    private bool _isError;

    [ObservableProperty]
    private bool _isBusy;

    public string KeyHint => HasKey ? Strings.AiKeyStored : Strings.AiKeyOptional;

    public string SourceText => AiTexts.SourceText(Source);

    public bool ShowSuccess => Message.Length > 0 && !IsError;

    public bool ShowError => Message.Length > 0 && IsError;

    public void Dispose() => _cancellation.Cancel();

    /// <summary>Liest den Zugang. Ohne eigenen Zugang bleibt das Formular leer, ohne Meldung.</summary>
    public async Task LoadAsync(CancellationToken cancellationToken)
    {
        var generation = _generation;
        var result = await ai.LoadAsync(cancellationToken);
        if (generation != _generation)
        {
            return;
        }

        Apply(result.Access);
        if (result.Status != AiStatus.Success)
        {
            Show(AiTexts.MessageFor(result.Status), isError: true);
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
    private Task SaveAsync() => RunAsync(async token => Finish(await ai.SaveAsync(Input(), token), Strings.AiSaved));

    [RelayCommand]
    private Task TestAsync() => RunAsync(async token => Finish(await ai.TestAsync(Input(), token), Strings.AiTestSucceeded));

    [RelayCommand]
    private Task DeleteAsync() => RunAsync(async token => Finish(await ai.DeleteAsync(token), Strings.AiDeleted));

    private AiInput Input() => new(BaseUrl, Model, ApiKey);

    private void Finish(AiResult result, string success)
    {
        if (result.Access is { } access)
        {
            Apply(access);
        }

        Show(result.Status == AiStatus.Success ? success : AiTexts.MessageFor(result.Status), result.Status != AiStatus.Success);
    }

    private void Apply(AiAccessDto? access)
    {
        BaseUrl = access?.BaseUrl ?? string.Empty;
        Model = access?.Model ?? string.Empty;
        ApiKey = string.Empty;
        HasKey = access?.HasKey ?? false;
        HasOwn = access?.HasOwn ?? false;
        Source = access?.Source ?? AiSource.None;
    }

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
