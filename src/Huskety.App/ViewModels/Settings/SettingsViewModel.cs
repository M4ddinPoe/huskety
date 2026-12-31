using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Reminders;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Die Einstellungen der App (nicht einer Liste): bisher die Sprache, gespeichert pro Geraet.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ILanguageSettings _settings;
    private readonly IReminderAlarms? _alarms;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowInexactAlarmsHint))]
    private bool _isOpen;

    [ObservableProperty]
    private LanguageChoice _selectedLanguage;

    public SettingsViewModel(
        ILanguageSettings settings, ThemeSettingsViewModel theme, AccountViewModel? account = null, IReminderAlarms? alarms = null)
        : this(settings, LanguageCatalog.Available(), theme, account, alarms)
    {
    }

    public SettingsViewModel(ILanguageSettings settings, IReadOnlyList<string> languages,
        ThemeSettingsViewModel? theme = null, AccountViewModel? account = null, IReminderAlarms? alarms = null)
    {
        _settings = settings;
        _alarms = alarms;
        Theme = theme;
        Account = account;
        Languages =
        [
            new LanguageChoice(null, Strings.LanguageSystem),
            .. languages.Select(code => new LanguageChoice(code, LanguageCatalog.DisplayName(code))),
        ];
        _selectedLanguage = Languages.FirstOrDefault(choice => IsSame(choice.Code, settings.Language)) ?? Languages[0];
    }

    /// <summary>Wird nach dem Speichern einer neuen Sprachwahl ausgeloest; die App baut die Oberflaeche dann neu auf.</summary>
    public event EventHandler? LanguageChanged;

    public IReadOnlyList<LanguageChoice> Languages { get; }

    /// <summary>Die Themenwahl; null, wenn die App ohne sie zusammengesetzt wurde.</summary>
    public ThemeSettingsViewModel? Theme { get; }

    public bool HasTheme => Theme is not null;

    /// <summary>Der Bereich "Konto"; null, wenn die App ohne ihn zusammengesetzt wurde.</summary>
    public AccountViewModel? Account { get; }

    public bool HasAccount => Account is not null;

    /// <summary>Der Knopf "Daten exportieren" (US-701b); null, wenn der Kopf keinen Speichern-Dialog bereitstellt.</summary>
    public ExportViewModel? Export { get; init; }

    public bool HasExport => Export is not null;

    /// <summary>Der Knopf "Daten importieren" (US-702b); null ohne Use Case. Im lokalen Modus blendet ihn das ViewModel selbst aus.</summary>
    public ImportViewModel? Import { get; init; }

    public bool HasImport => Import is not null;

    /// <summary>
    /// Android ohne Berechtigung fuer genaue Alarme: Erinnerungen koennen sich verspaeten. Wird beim Oeffnen neu gelesen, weil
    /// der Nutzer die Berechtigung in den Systemeinstellungen jederzeit aendern kann.
    /// </summary>
    public bool ShowInexactAlarmsHint => _alarms is { ExactAlarmsAllowed: false };

    [RelayCommand]
    private void Toggle() => IsOpen = !IsOpen;

    [RelayCommand]
    private void Open() => IsOpen = true;

    partial void OnSelectedLanguageChanged(LanguageChoice value)
    {
        _settings.Save(value.Code);
        LanguageChanged?.Invoke(this, EventArgs.Empty);
    }

    private static bool IsSame(string? left, string? right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
