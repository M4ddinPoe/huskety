using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Persistence;
using Huskety.App.ViewModels.Tasks;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Tasks;

public sealed class TaskMoveTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task MoveAsync_VonListeInEingangUndZurueck_HaengtAnsEndeAn()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inbox = (await fixture.Service.GetListsAsync(_none))[0];
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var first = await fixture.TaskService.AddAsync(list.Id, "Erste", _none);
        await fixture.TaskService.AddAsync(inbox.Id, "Schon da", _none);

        await fixture.TaskService.MoveAsync(first.Id, inbox.Id, _none);

        Assert.Empty(await fixture.TaskService.GetTasksAsync(list.Id, _none));
        Assert.Equal(["Schon da", "Erste"], (await fixture.TaskService.GetTasksAsync(inbox.Id, _none)).Select(task => task.Title));
        await fixture.TaskService.MoveAsync(first.Id, list.Id, _none);
        Assert.Equal(["Erste"], (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Select(task => task.Title));
    }

    [Fact]
    public async Task MoveAsync_Aufgabe_StempeltNurListeUndSortierung()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var before = await fixture.Tasks.FindAsync(task.Id, _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));

        await fixture.TaskService.MoveAsync(task.Id, other.Id, _none);

        var after = await fixture.Tasks.FindAsync(task.Id, _none);
        Assert.Equal(other.Id, after!.ListId.Value);
        Assert.True(after.ListId.UpdatedAt > before!.ListId.UpdatedAt);
        Assert.Equal(before.Title, after.Title);
        Assert.Equal(before.Completed, after.Completed);
    }

    [Fact]
    public async Task MoveAsync_GleicheListe_AendertNichts()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var before = await fixture.Tasks.FindAsync(task.Id, _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));

        await fixture.TaskService.MoveAsync(task.Id, list.Id, _none);

        Assert.Equal(before, await fixture.Tasks.FindAsync(task.Id, _none));
    }

    [Fact]
    public async Task MoveAsync_UnbekannteOderGeloeschteZielliste_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var gone = await fixture.Service.CreateAsync("Weg", _none);
        await fixture.Service.DeleteAsync(gone.Id, _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.MoveAsync(task.Id, Guid.NewGuid(), _none));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.MoveAsync(task.Id, gone.Id, _none));
        Assert.Single(await fixture.TaskService.GetTasksAsync(list.Id, _none));
    }

    [Fact]
    public async Task MoveAsync_GeloeschteAufgabe_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        await fixture.TaskService.DeleteAsync(task.Id, _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.MoveAsync(task.Id, other.Id, _none));
    }

    [Fact]
    public async Task MoveToAsync_Aufgabe_VerschwindetAusAnsichtUndAktualisiertZaehler()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        var counts = new Dictionary<Guid, int>();
        viewModel.CountChanged += (id, count) => counts[id] = count;
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.Items[0].MoveToAsync(other.Id);

        Assert.Empty(viewModel.Items);
        Assert.Equal((0, 1), (counts[list.Id], counts[other.Id]));
    }

    [Fact]
    public async Task MoveTaskAsync_AufgabeInAndereListe_WirdVerschoben()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.MoveTaskAsync(task.Id, other.Id);

        Assert.Empty(viewModel.Items);
        Assert.Equal(other.Id, (await fixture.Tasks.FindAsync(task.Id, _none))!.ListId.Value);
    }

    [Fact]
    public async Task SelectedTarget_AktuelleListe_LaesstAufgabeStehen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.Items[0].MoveToAsync(list.Id);

        Assert.Single(viewModel.Items);
        Assert.Null(viewModel.Items[0].SelectedTarget);
    }

    [Fact]
    public async Task SelectedTarget_ZielGesetzt_VerschiebtAufgabe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);
        var moved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        viewModel.Items.CollectionChanged += (_, _) => moved.TrySetResult();

        viewModel.Items[0].SelectedTarget = new MoveTarget(other.Id, other.Name);
        await moved.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);

        Assert.Empty(viewModel.Items);
        Assert.Equal(other.Id, (await fixture.Tasks.FindAsync(task.Id, _none))!.ListId.Value);
    }

    [Fact]
    public async Task MoveToAsync_MovedCallbackWirft_ZeigtFehlerStattAusnahme()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var item = new TaskItemViewModel(
            task,
            fixture.TaskService,
            _ => Task.CompletedTask,
            null,
            (_, _) => throw new InvalidOperationException());

        await item.MoveToAsync(other.Id);

        Assert.True(item.SaveFailed);
        Assert.Null(item.SelectedTarget);
    }

    [Fact]
    public async Task MoveToAsync_UnbekannteZielliste_ZeigtFehlerUndBehaeltAufgabe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.Items[0].MoveToAsync(Guid.NewGuid());

        Assert.True(viewModel.Items[0].SaveFailed);
        Assert.Single(viewModel.Items);
    }

    [Fact]
    public async Task MoveToAsync_ZweiterWechselWaehrendVerschieben_WirdIgnoriert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var gate = gated.HoldMove(task.Id);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();

        var first = item.MoveToAsync(other.Id);
        await item.MoveToAsync(list.Id);
        gate.SetResult();
        await first;

        Assert.Equal(1, gated.MoveCalls);
        Assert.Empty(viewModel.Items);
        Assert.Equal(other.Id, (await fixture.Tasks.FindAsync(task.Id, _none))!.ListId.Value);
    }

    [Fact]
    public async Task MoveToAsync_ZielwechselWaehrendVerschieben_LaedtAngezeigteZielliste()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var gate = gated.HoldMove(task.Id);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);

        var move = viewModel.Items.Single().MoveToAsync(other.Id);
        await viewModel.ShowAsync(other.Id, other.Name);
        gate.SetResult();
        await move;

        Assert.Equal(task.Id, viewModel.Items.Single().Id);
    }

    [Fact]
    public void MoveToList_Aufgabe_SetztListeUndSortierungMitZeitstempel()
    {
        var clock = new TestClock();
        var task = TodoTask.Create(Guid.NewGuid(), "A", 0, clock);
        var later = clock.GetUtcNow().AddMinutes(1);
        var target = Guid.NewGuid();

        var moved = task.MoveToList(target, 5000, later);

        Assert.Equal((target, later, 5000L, later), (moved.ListId.Value, moved.ListId.UpdatedAt, moved.SortOrder.Value, moved.SortOrder.UpdatedAt));
        Assert.Equal(task.Title, moved.Title);
    }
}
