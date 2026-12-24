using CommunityToolkit.Mvvm.ComponentModel;
using Huskety.App.Application.Abstractions;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Settings;

/// <summary>Die Themenwahl (System, hell, dunkel); wirkt sofort, ohne die Oberflaeche neu aufzubauen.</summary>
public sealed partial class ThemeSettingsViewModel : ObservableObject
{
    private readonly IThemeSettings _settings;

    [ObservableProperty]
    private ThemeChoice _selected;

    public ThemeSettingsViewModel(IThemeSettings settings)
    {
        _settings = settings;
        Choices =
        [
            new ThemeChoice(ThemeMode.System, Strings.ThemeSystem),
            new ThemeChoice(ThemeMode.Light, Strings.ThemeLight),
            new ThemeChoice(ThemeMode.Dark, Strings.ThemeDark),
        ];
        _selected = Choices.First(choice => choice.Mode == settings.Theme);
    }

    /// <summary>Wird nach dem Speichern einer neuen Wahl ausgeloest; die App setzt dann das Thema.</summary>
    public event EventHandler? ThemeChanged;

    public IReadOnlyList<ThemeChoice> Choices { get; }

    public ThemeMode Mode => Selected.Mode;

    partial void OnSelectedChanged(ThemeChoice value)
    {
        _settings.Save(value.Mode);
        ThemeChanged?.Invoke(this, EventArgs.Empty);
    }
}
