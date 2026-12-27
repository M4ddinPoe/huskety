using Huskety.App.Application.Today;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests;

public sealed class MainViewModelDetailsTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<MainViewModel> CreateAsync(ListFixture fixture)
    {
        var list = await fixture.Service.CreateAsync("Einkauf", _none);
        await fixture.Service.CreateAsync("Zweite", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        await fixture.TaskService.SetDueAsync(task.Id, new DateOnly(2026, 3, 1), null, _none);
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var tasks = new TasksViewModel(fixture.TaskService, fixture.NoteService, fixture.ReminderService, clock: fixture.Clock);
        var service = new TodayService(fixture.Tasks, fixture.Lists, fixture.Notes, fixture.Clock);
        var today = new TodayViewModel(service, fixture.TaskService, fixture.Clock);
        await today.ReloadAsync();
        return new MainViewModel(lists, tasks, today);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private static async Task<TaskItemViewModel> OpenTaskAsync(MainViewModel main)
    {
        main.Lists.Selected = main.Lists.Items[0];
        await WaitUntilAsync(() => main.Tasks.Items.Count == 1);
        main.Tasks.SelectCommand.Execute(main.Tasks.Items[0]);
        await WaitUntilAsync(() => main.Tasks.Items[0].Note!.IsOpen);
        return main.Tasks.Items[0];
    }

    [Fact]
    public async Task SelectCommand_AufgabeGewaehlt_ZeigtDetailsNebenDenAufgaben()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);

        var item = await OpenTaskAsync(main);

        Assert.True(item.IsSelected);
        Assert.True(main.ShowTaskDetails);
        Assert.True(main.ShowTasksPage);
    }

    [Fact]
    public async Task BackCommand_SchmalMitDetails_FuehrtErstZurListeDannZurUebersicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        main.IsNarrow = true;
        await OpenTaskAsync(main);
        Assert.False(main.ShowTasksPage);

        main.BackCommand.Execute(null);
        var afterFirst = (main.ShowDetails, main.ShowTasksPage, main.ShowSidebar);
        main.BackCommand.Execute(null);

        Assert.Equal((false, true, false), afterFirst);
        Assert.True(main.ShowSidebar);
    }

    [Fact]
    public async Task OpenCommand_AufgabeInHeute_OeffnetDetailsOhneHeuteZuVerlassen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        main.Today!.SelectCommand.Execute(null);
        await WaitUntilAsync(() => main.Today.Items.Count == 1);

        main.Today.OpenCommand.Execute(main.Today.Items[0]);
        await WaitUntilAsync(() => main.ShowTaskDetails && main.Today.Items.Count == 1 && main.Today.Items[0].IsSelected);

        await main.Today.ReloadAsync();

        Assert.True(main.ShowToday);
        Assert.Null(main.Lists.Selected);
        Assert.Equal("Milch", main.Tasks.Selected?.Title);
        Assert.True(main.Today.Items.Single().IsSelected);
    }

    [Fact]
    public async Task CloseDetailsCommand_NotizGeaendert_SpeichertDenEntwurf()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        var item = await OpenTaskAsync(main);
        item.Note!.Text = "Bio";

        main.CloseDetailsCommand.Execute(null);
        await WaitUntilAsync(() => !item.Note.HasUnsavedText);

        Assert.False(main.ShowDetails);
        Assert.Equal("Bio", await fixture.NoteService.GetAsync(item.Id, _none));
    }

    [Fact]
    public async Task MoveToAsync_DetailsOffen_BleibenStehen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        var item = await OpenTaskAsync(main);

        await main.Lists.MoveToAsync(main.Lists.Items[0], 1);

        Assert.Equal(["Zweite", "Einkauf"], main.Lists.Items.Select(list => list.Name));
        Assert.Same(item, main.Tasks.Selected);
        Assert.True(main.ShowTaskDetails);
    }

    [Fact]
    public async Task DeleteCommand_AngezeigteAufgabe_SchliesstDieDetails()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        var item = await OpenTaskAsync(main);

        await item.DeleteCommand.ExecuteAsync(null);

        Assert.Null(main.Tasks.Selected);
        Assert.False(main.ShowDetails);
    }

    [Fact]
    public async Task ToggleSettingsCommand_ListeGewechselt_SchliesstDieEinstellungen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        await OpenTaskAsync(main);

        main.ToggleSettingsCommand.Execute(null);
        var opened = (main.ShowSettingsPanel, main.ShowTaskDetails);
        main.Lists.Selected = main.Lists.Items[1];

        Assert.Equal((true, false), opened);
        Assert.False(main.ShowSettingsPanel);
    }
}
