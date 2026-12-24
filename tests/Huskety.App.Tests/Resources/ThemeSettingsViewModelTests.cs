using Huskety.App.Application.Abstractions;
using Huskety.App.ViewModels.Settings;

namespace Huskety.App.Tests.Resources;

public sealed class ThemeSettingsViewModelTests
{
    [Fact]
    public void Selected_Neu_FolgtDerGespeichertenWahl()
    {
        var viewModel = new ThemeSettingsViewModel(new FakeTheme(ThemeMode.Dark));

        Assert.Equal(ThemeMode.Dark, viewModel.Mode);
    }

    [Fact]
    public void Selected_Neu_OhneWahlFolgtDemSystem()
    {
        var viewModel = new ThemeSettingsViewModel(new FakeTheme());

        Assert.Equal(ThemeMode.System, viewModel.Mode);
    }

    [Fact]
    public void Selected_Umgestellt_SpeichertUndMeldetDenWechsel()
    {
        var settings = new FakeTheme();
        var viewModel = new ThemeSettingsViewModel(settings);
        var raised = 0;
        viewModel.ThemeChanged += (_, _) => raised++;

        viewModel.Selected = viewModel.Choices.Single(choice => choice.Mode == ThemeMode.Light);

        Assert.Equal(ThemeMode.Light, settings.Theme);
        Assert.Equal(1, raised);
    }

    private sealed class FakeTheme(ThemeMode theme = ThemeMode.System) : IThemeSettings
    {
        public ThemeMode Theme { get; private set; } = theme;

        public void Save(ThemeMode theme) => Theme = theme;
    }
}
