using Huskety.App.Application.Abstractions;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Settings;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Resources;

public sealed class MainViewModelTabBarTests
{
    private static async Task<(MainViewModel Main, SettingsViewModel Settings)> CreateAsync(ListFixture fixture)
    {
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var settings = new SettingsViewModel(new NoLanguage(), ["en"]);
        var main = new MainViewModel(lists, new TasksViewModel(fixture.TaskService), settings: settings) { IsNarrow = true };
        return (main, settings);
    }

    [Fact]
    public async Task ShowTabBar_SchmalOhneEinstellungen_IstWahr()
    {
        using var fixture = await ListFixture.CreateAsync();

        var (main, _) = await CreateAsync(fixture);

        Assert.True(main.ShowTabBar);
    }

    [Fact]
    public async Task ShowTabBar_EinstellungenGeoeffnet_BlendetTabLeisteAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, settings) = await CreateAsync(fixture);
        var changed = new List<string?>();
        main.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        settings.ToggleCommand.Execute(null);

        Assert.False(main.ShowTabBar);
        Assert.Contains(nameof(MainViewModel.ShowTabBar), changed);
    }

    [Fact]
    public async Task ShowTabBar_EinstellungenWiederGeschlossen_ZeigtTabLeiste()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, settings) = await CreateAsync(fixture);
        settings.ToggleCommand.Execute(null);

        settings.ToggleCommand.Execute(null);

        Assert.True(main.ShowTabBar);
    }

    [Fact]
    public async Task ShowTabBar_Breit_IstFalsch()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, _) = await CreateAsync(fixture);

        main.IsNarrow = false;

        Assert.False(main.ShowTabBar);
    }

    private sealed class NoLanguage : ILanguageSettings
    {
        public string? Language => null;

        public void Save(string? language)
        {
            // Nicht gebraucht.
        }
    }
}
