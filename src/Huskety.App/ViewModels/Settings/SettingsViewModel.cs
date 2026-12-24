using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Huskety.App.Application.Abstractions;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Die Einstellungen der App (nicht einer Liste): bisher die Sprache, gespeichert pro Geraet.</summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ILanguageSettings _settings;

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private LanguageChoice _selectedLanguage;

    public SettingsViewModel(ILanguageSettings settings)
        : this(settings, LanguageCatalog.Available())
    {
    }

    public SettingsViewModel(ILanguageSettings settings, IReadOnlyList<string> languages)
    {
        _settings = settings;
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
