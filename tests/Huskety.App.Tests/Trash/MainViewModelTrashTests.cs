using Huskety.App.Application.Today;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;
using Huskety.App.ViewModels.Trash;

namespace Huskety.App.Tests.Trash;

public sealed class MainViewModelTrashTests
{
    private static async Task<(MainViewModel Main, TrashViewModel Trash, TodayViewModel Today, ListsViewModel Lists)> CreateAsync(ListFixture fixture)
    {
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var today = new TodayViewModel(new TodayService(fixture.Tasks, fixture.Lists, fixture.Notes, fixture.Clock), fixture.TaskService, fixture.Clock);
        var trash = new TrashViewModel(fixture.Trash);
        var main = new MainViewModel(lists, new TasksViewModel(fixture.TaskService), today, trash);
        return (main, trash, today, lists);
    }

    [Fact]
    public async Task Konstruktor_MitPapierkorb_StelltDieKachelDerListenuebersichtBereit()
    {
        using var fixture = await ListFixture.CreateAsync();

        var (_, trash, _, lists) = await CreateAsync(fixture);

        Assert.Same(trash, lists.Trash);
    }

    [Fact]
    public async Task SelectCommand_PapierkorbGewaehlt_ZeigtPapierkorbStattEditor()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, _, lists) = await CreateAsync(fixture);
        lists.Selected = lists.Inbox;

        trash.SelectCommand.Execute(null);

        Assert.True(main.ShowTrash);
        Assert.False(main.ShowEditor);
        Assert.False(main.ShowPlaceholder);
        Assert.Null(lists.Selected);
    }

    [Fact]
    public async Task SelectCommand_PapierkorbBeiOffenenEinstellungen_SchliesstDenDetailbereich()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        var (main, trash, _, lists) = await CreateAsync(fixture);
        lists.Selected = lists.Items[0];
        main.ToggleSettingsCommand.Execute(null);
        Assert.True(main.ShowDetails);

        trash.SelectCommand.Execute(null);

        Assert.False(main.IsSettingsOpen);
        Assert.False(main.ShowDetails);
    }

    [Fact]
    public async Task SelectCommand_PapierkorbNachHeute_BlendetHeuteAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, today, _) = await CreateAsync(fixture);
        today.SelectCommand.Execute(null);

        trash.SelectCommand.Execute(null);

        Assert.True(main.ShowTrash);
        Assert.False(main.ShowToday);
        Assert.False(today.IsSelected);
    }

    [Fact]
    public async Task SelectCommand_HeuteNachPapierkorb_BlendetPapierkorbAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, today, _) = await CreateAsync(fixture);
        trash.SelectCommand.Execute(null);

        today.SelectCommand.Execute(null);

        Assert.True(main.ShowToday);
        Assert.False(main.ShowTrash);
        Assert.False(trash.IsSelected);
    }

    [Fact]
    public async Task Selected_ListeNachPapierkorbGewaehlt_BlendetPapierkorbAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, _, lists) = await CreateAsync(fixture);
        trash.SelectCommand.Execute(null);

        lists.Selected = lists.Inbox;

        Assert.False(main.ShowTrash);
        Assert.True(main.ShowEditor);
        Assert.False(trash.IsSelected);
    }

    [Fact]
    public async Task ShowPlaceholder_BreitMitPapierkorb_IstFalse()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, _, _) = await CreateAsync(fixture);
        Assert.True(main.ShowPlaceholder);

        trash.SelectCommand.Execute(null);

        Assert.False(main.ShowPlaceholder);
        Assert.True(main.ShowSidebar);
        Assert.False(main.ShowBack);
    }

    [Fact]
    public async Task ShowSidebar_SchmalMitPapierkorb_ZeigtZurueckStattListen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, _, _) = await CreateAsync(fixture);
        main.IsNarrow = true;
        Assert.True(main.ShowSidebar);
        Assert.False(main.ShowBack);

        trash.SelectCommand.Execute(null);

        Assert.False(main.ShowSidebar);
        Assert.True(main.ShowBack);
        Assert.False(main.ShowPlaceholder);
    }

    [Fact]
    public async Task BackCommand_SchmalMitPapierkorb_ZeigtWiederDieListen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, _, _) = await CreateAsync(fixture);
        main.IsNarrow = true;
        trash.SelectCommand.Execute(null);

        main.BackCommand.Execute(null);

        Assert.False(main.ShowTrash);
        Assert.False(trash.IsSelected);
        Assert.True(main.ShowSidebar);
        Assert.False(main.ShowBack);
    }

    [Fact]
    public async Task BackCommand_SchmalMitListe_ZeigtWiederDieListen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, _, _, lists) = await CreateAsync(fixture);
        main.IsNarrow = true;
        lists.Selected = lists.Inbox;
        Assert.False(main.ShowSidebar);

        main.BackCommand.Execute(null);

        Assert.Null(lists.Selected);
        Assert.True(main.ShowSidebar);
    }

    [Fact]
    public async Task IsNarrow_PapierkorbGewaehltUndWiederBreit_ZeigtSeitenleisteUndKeinenZurueckButton()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, trash, _, _) = await CreateAsync(fixture);
        main.IsNarrow = true;
        trash.SelectCommand.Execute(null);

        main.IsNarrow = false;

        Assert.True(main.ShowSidebar);
        Assert.False(main.ShowBack);
        Assert.True(main.ShowTrash);
    }
}
