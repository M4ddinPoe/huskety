using Huskety.App.Application.Abstractions;
using Huskety.App.Resources;
using Huskety.App.ViewModels.Settings;

namespace Huskety.App.Tests.Resources;

public sealed class SettingsViewModelTests
{
    [Fact]
    public void Languages_Neu_BeginntMitSystemspracheUndHatAlleSprachen()
    {
        var viewModel = new SettingsViewModel(new FakeSettings(), ["de", "en", "nb"]);

        Assert.Equal([null, "de", "en", "nb"], viewModel.Languages.Select(choice => choice.Code));
        Assert.Equal("Deutsch", viewModel.Languages[1].Name);
    }

    [Fact]
    public void SelectedLanguage_Neu_FolgtDerGespeichertenWahl()
    {
        var viewModel = new SettingsViewModel(new FakeSettings("de"), ["de", "en"]);

        Assert.Equal("de", viewModel.SelectedLanguage.Code);
    }

    [Fact]
    public void SelectedLanguage_Neu_OhneWahlIstSystemsprache()
    {
        var viewModel = new SettingsViewModel(new FakeSettings(), ["de", "en"]);

        Assert.Null(viewModel.SelectedLanguage.Code);
    }

    [Fact]
    public void SelectedLanguage_Umgestellt_SpeichertUndMeldetDenWechsel()
    {
        var settings = new FakeSettings();
        var viewModel = new SettingsViewModel(settings, ["de", "en"]);
        var raised = 0;
        viewModel.LanguageChanged += (_, _) => raised++;

        viewModel.SelectedLanguage = viewModel.Languages.Single(choice => choice.Code == "de");

        Assert.Equal("de", settings.Language);
        Assert.Equal(1, raised);
    }

    [Fact]
    public void ToggleCommand_Ausgefuehrt_OeffnetUndSchliesst()
    {
        var viewModel = new SettingsViewModel(new FakeSettings(), ["en"]);

        viewModel.ToggleCommand.Execute(null);
        var opened = viewModel.IsOpen;
        viewModel.ToggleCommand.Execute(null);

        Assert.True(opened);
        Assert.False(viewModel.IsOpen);
    }

    [Fact]
    public void Available_OrdnerMitSprachdatei_NimmtDieSpracheOhneCodeaenderungAuf()
    {
        var folder = Path.Combine(Path.GetTempPath(), "huskety-cat-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(folder, "nb"));
        File.WriteAllText(Path.Combine(folder, "nb", "Huskety.App.resources.dll"), string.Empty);
        Directory.CreateDirectory(Path.Combine(folder, "fremd"));

        try
        {
            Assert.Equal(["en", "nb"], LanguageCatalog.Available(folder));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void Available_BuildAusgabe_EnthaeltDeutschUndEnglisch()
    {
        var languages = LanguageCatalog.Available();

        Assert.Contains("de", languages);
        Assert.Contains("en", languages);
    }

    private sealed class FakeSettings(string? language = null) : ILanguageSettings
    {
        public string? Language { get; private set; } = language;

        public void Save(string? language) => Language = language;
    }
}
