using Huskety.App.Application.Today;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests.Today;

public sealed class TodayViewModelTests
{
    private static readonly CancellationToken _none = CancellationToken.None;
    private static readonly DateOnly _today = new(2026, 3, 1);

    private static (TodayViewModel ViewModel, ManualTimeProvider Time) Create(ListFixture fixture)
    {
        var time = new ManualTimeProvider();
        var service = new TodayService(fixture.Tasks, fixture.Lists, fixture.Notes, time);
        return (new TodayViewModel(service, fixture.TaskService, time), time);
    }

    private static async Task<Guid> AddDueAsync(ListFixture fixture, string list, string title, DateOnly day)
    {
        var created = await fixture.Service.CreateAsync(list, _none);
        var task = await fixture.TaskService.AddAsync(created.Id, title, _none);
        await fixture.TaskService.SetDueAsync(task.Id, day, null, _none);
        return task.Id;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    [Fact]
    public async Task ReloadAsync_FaelligeAufgaben_ZeigtTitelListennameUndAnzahl()
    {
        using var fixture = await ListFixture.CreateAsync();
        await AddDueAsync(fixture, "Einkauf", "Milch", _today);
        var (viewModel, _) = Create(fixture);

        await viewModel.ReloadAsync();

        var item = Assert.Single(viewModel.Items);
        Assert.Equal(("Milch", "Einkauf"), (item.Title, item.ListName));
        Assert.Equal(1, viewModel.Count);
        Assert.False(viewModel.IsEmpty);
    }

    [Fact]
    public async Task ReloadAsync_AufgabenAusZweiListen_GruppiertNachListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        await AddDueAsync(fixture, "Einkauf", "Milch", _today);
        await AddDueAsync(fixture, "Projekte", "Angebot", _today.AddDays(-1));
        var (viewModel, _) = Create(fixture);

        await viewModel.ReloadAsync();

        Assert.Equal(["Projekte", "Einkauf"], viewModel.Groups.Select(group => group.Name));
        Assert.Equal(viewModel.Items, viewModel.Groups.SelectMany(group => group.Items));
    }

    [Fact]
    public async Task MarkOpen_NachNeuladen_BleibtDieAufgabeHervorgehoben()
    {
        using var fixture = await ListFixture.CreateAsync();
        var id = await AddDueAsync(fixture, "Einkauf", "Milch", _today);
        var (viewModel, _) = Create(fixture);
        await viewModel.ReloadAsync();
        viewModel.MarkOpen(id);

        await viewModel.ReloadAsync();

        Assert.True(Assert.Single(viewModel.Items).IsSelected);
    }

    [Fact]
    public async Task ReloadAsync_NichtsFaellig_IstLeer()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (viewModel, _) = Create(fixture);

        await viewModel.ReloadAsync();

        Assert.True(viewModel.IsEmpty);
        Assert.Equal(0, viewModel.Count);
    }

    [Fact]
    public async Task ToggleCommand_Abgehakt_BlendetAufgabeAusUndSpeichertSie()
    {
        using var fixture = await ListFixture.CreateAsync();
        var id = await AddDueAsync(fixture, "Einkauf", "Milch", _today);
        var (viewModel, _) = Create(fixture);
        await viewModel.ReloadAsync();
        var item = viewModel.Items.Single();

        item.IsCompleted = true;
        await item.ToggleCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.Items);
        var saved = Assert.Single(await fixture.TaskService.GetTasksAsync((await fixture.UserListsAsync()).Single().Id, _none));
        Assert.Equal((id, true), (saved.Id, saved.Completed));
    }

    [Fact]
    public async Task Refresh_NeuerStand_LaedtNeu()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (viewModel, _) = Create(fixture);
        await viewModel.ReloadAsync();
        await AddDueAsync(fixture, "Einkauf", "Milch", _today);

        viewModel.Refresh();
        await WaitUntilAsync(() => viewModel.Count == 1);

        Assert.Equal("Milch", viewModel.Items.Single().Title);
    }

    [Fact]
    public async Task Refresh_Neu_PlantDenZeitgeberAufDieNaechsteMitternacht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (viewModel, time) = Create(fixture);

        viewModel.Refresh();

        Assert.Equal(TimeSpan.FromHours(15.5), Assert.Single(time.Timers).DueTime);
    }

    [Fact]
    public async Task Mitternacht_TagWechselt_LaedtNeuUndPlantDenNaechstenTag()
    {
        using var fixture = await ListFixture.CreateAsync();
        await AddDueAsync(fixture, "Einkauf", "Morgen", _today.AddDays(1));
        var (viewModel, time) = Create(fixture);
        viewModel.Refresh();
        await viewModel.ReloadAsync();
        Assert.Empty(viewModel.Items);
        time.Advance(TimeSpan.FromHours(15.5));

        time.Timers[0].Fire();
        await WaitUntilAsync(() => viewModel.Count == 1);

        Assert.Equal("Morgen", viewModel.Items.Single().Title);
        Assert.Equal(TimeSpan.FromHours(24), time.Timers[^1].DueTime);
        Assert.True(time.Timers[0].IsDisposed);
    }

    [Fact]
    public async Task ReloadAsync_LadenScheitert_ZeigtFehlerStattLeerzustand()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = new TodayViewModel(new FailingTodayService(), fixture.TaskService, new ManualTimeProvider());

        await viewModel.ReloadAsync();

        Assert.True(viewModel.LoadFailed);
        Assert.False(viewModel.IsEmpty);
        Assert.Empty(viewModel.Items);
    }

    [Fact]
    public async Task ToggleCommand_SpeichernScheitert_SetztHaekchenZurueckUndMeldetFehler()
    {
        using var fixture = await ListFixture.CreateAsync();
        var completedCalls = 0;
        var dto = new TodayTaskDto(Guid.NewGuid(), "Milch", Guid.NewGuid(), "Einkauf", false, "#2E9E6A", "ShoppingCart", _today, null, false);
        var item = new TodayItemViewModel(dto, new FailingTaskService(), _ =>
        {
            completedCalls++;
            return Task.CompletedTask;
        });

        item.IsCompleted = true;
        await item.ToggleCommand.ExecuteAsync(null);

        Assert.False(item.IsCompleted);
        Assert.True(item.SaveFailed);
        Assert.Equal(0, completedCalls);
    }

    [Fact]
    public async Task Dispose_ZeitgeberLaeuft_StopptIhn()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (viewModel, time) = Create(fixture);
        viewModel.Refresh();

        viewModel.Dispose();

        Assert.True(Assert.Single(time.Timers).IsDisposed);
    }
}
