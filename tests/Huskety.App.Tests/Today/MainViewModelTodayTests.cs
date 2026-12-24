using Huskety.App.Application.Today;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests.Today;

public sealed class MainViewModelTodayTests
{
    private static async Task<(MainViewModel Main, TodayViewModel Today, ListsViewModel Lists)> CreateAsync(ListFixture fixture)
    {
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var today = new TodayViewModel(new TodayService(fixture.Tasks, fixture.Lists, fixture.Notes, fixture.Clock), fixture.TaskService, fixture.Clock);
        return (new MainViewModel(lists, new TasksViewModel(fixture.TaskService), today), today, lists);
    }

    [Fact]
    public async Task Konstruktor_MitHeute_StelltDieKachelDerListenuebersichtBereit()
    {
        using var fixture = await ListFixture.CreateAsync();

        var (_, today, lists) = await CreateAsync(fixture);

        Assert.Same(today, lists.Today);
    }

    [Fact]
    public async Task SelectCommand_KachelGewaehlt_ZeigtHeuteStattEditor()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, today, lists) = await CreateAsync(fixture);
        lists.Selected = lists.Inbox;

        today.SelectCommand.Execute(null);

        Assert.True(main.ShowToday);
        Assert.False(main.ShowEditor);
        Assert.False(main.ShowPlaceholder);
        Assert.Null(lists.Selected);
    }

    [Fact]
    public async Task Selected_ListeNachHeuteGewaehlt_BlendetHeuteAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, today, lists) = await CreateAsync(fixture);
        today.SelectCommand.Execute(null);

        lists.Selected = lists.Inbox;

        Assert.False(main.ShowToday);
        Assert.True(main.ShowEditor);
        Assert.False(today.IsSelected);
    }

    [Fact]
    public async Task BackCommand_SchmalMitHeute_ZeigtWiederDieListen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, today, _) = await CreateAsync(fixture);
        main.IsNarrow = true;
        today.SelectCommand.Execute(null);
        Assert.True(main.ShowBack);
        Assert.False(main.ShowSidebar);

        main.BackCommand.Execute(null);

        Assert.False(main.ShowToday);
        Assert.True(main.ShowSidebar);
    }
}
