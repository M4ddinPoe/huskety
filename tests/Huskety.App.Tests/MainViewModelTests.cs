using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Tasks;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests;

public sealed class MainViewModelTests
{
    [Fact]
    public async Task Title_Neu_IstNichtLeer()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders), new TasksViewModel(fixture.TaskService));

        Assert.False(string.IsNullOrWhiteSpace(viewModel.Title));
    }

    [Fact]
    public async Task EmptyStateText_Neu_KommtAusDenRessourcen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders), new TasksViewModel(fixture.TaskService));

        Assert.NotEqual(nameof(MainViewModel.EmptyStateText), viewModel.EmptyStateText);
    }

    [Fact]
    public async Task Selected_ListeGewaehlt_ZeigtAufgabenUndAktualisiertZaehler()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        await fixture.TaskService.AddAsync(list.Id, "Milch", CancellationToken.None);
        await fixture.TaskService.AddAsync(list.Id, "Brot", CancellationToken.None);
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var tasks = new TasksViewModel(fixture.TaskService);
        var counted = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        tasks.CountChanged += (_, count) => counted.TrySetResult(count);
        _ = new MainViewModel(lists, tasks);

        lists.Selected = lists.Items.Single();
        var count = await counted.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Equal(2, count);
        Assert.Equal("Einkauf", tasks.ListName);
        Assert.Equal(["Milch", "Brot"], tasks.Items.Select(item => item.Title));
        Assert.Equal(2, lists.Selected.TaskCount);
        Assert.Equal(2, lists.Items.Single().TaskCount);
    }

    [Fact]
    public async Task CountChanged_AufgabeAngelegt_AktualisiertDeleteQuestionDerGewaehltenListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var tasks = new TasksViewModel(fixture.TaskService);
        _ = new MainViewModel(lists, tasks);
        lists.Selected = lists.Items.Single();
        await tasks.ShowAsync(lists.Selected.Id, lists.Selected.Name);
        var before = lists.Editor!.DeleteQuestion;

        tasks.NewTitle = "Milch";
        await tasks.AddCommand.ExecuteAsync(null);

        Assert.Equal(1, lists.Selected.TaskCount);
        Assert.NotEqual(before, lists.Editor!.DeleteQuestion);
    }

    [Fact]
    public async Task Selected_LadenScheitert_ZeigtFehlerStattLeerzustand()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var tasks = new TasksViewModel(new GatedTaskService(fixture.TaskService) { FailLoad = true });
        _ = new MainViewModel(lists, tasks);

        lists.Selected = lists.Items.Single();
        await tasks.ShowAsync(lists.Selected.Id, lists.Selected.Name);

        Assert.True(tasks.LoadFailed);
        Assert.False(tasks.IsEmpty);
        Assert.False(tasks.AddCommand.CanExecute(null));
    }
}
