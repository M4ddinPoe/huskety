using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class TasksViewModelSortTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task ReorderAsync_EigeneReihenfolge_VerschiebtZeileUndSpeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        await fixture.TaskService.AddAsync(list.Id, "B", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.ReorderAsync(viewModel.Items[1], 0);

        Assert.Equal(["B", "A"], viewModel.Items.Select(item => item.Title));
        await viewModel.ShowAsync(list.Id, list.Name);
        Assert.Equal(["B", "A"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task ToggleSortCommand_Umschalten_SperrtZiehenUndOrdnetNachDatum()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Ohne", _none);
        var dated = await fixture.TaskService.AddAsync(list.Id, "Mit", _none);
        await fixture.TaskService.SetDueAsync(dated.Id, new DateOnly(2027, 1, 1), null, _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.ToggleSortCommand.ExecuteAsync(null);

        Assert.True(viewModel.SortByDate);
        Assert.False(viewModel.CanReorder);
        Assert.Equal(["Mit", "Ohne"], viewModel.Items.Select(item => item.Title));
        await viewModel.ReorderAsync(viewModel.Items[1], 0);
        Assert.Equal(["Mit", "Ohne"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task ToggleSortCommand_ZweimalUmgeschaltet_ZeigtEigeneReihenfolgeWieder()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        var second = await fixture.TaskService.AddAsync(list.Id, "B", _none);
        await fixture.TaskService.SetDueAsync(second.Id, new DateOnly(2027, 1, 1), null, _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.ToggleSortCommand.ExecuteAsync(null);
        await viewModel.ToggleSortCommand.ExecuteAsync(null);

        Assert.False(viewModel.SortByDate);
        Assert.True(viewModel.CanReorder);
        Assert.Equal(["A", "B"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task ShowAsync_ListeNachDatum_MerktSichDieSortierungJeListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(first.Id, first.Name);
        await viewModel.ToggleSortCommand.ExecuteAsync(null);

        await viewModel.ShowAsync(second.Id, second.Name);
        Assert.False(viewModel.SortByDate);
        await viewModel.ShowAsync(first.Id, first.Name);

        Assert.True(viewModel.SortByDate);
    }

    [Fact]
    public async Task ShowAsync_SortLesenUeberholt_UebernimmtSortierDerAelterenListeNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        await fixture.TaskService.SetSortByDateAsync(first.Id, true, _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        var gate = gated.HoldSortRead(first.Id);

        var slow = viewModel.ShowAsync(first.Id, first.Name);
        var result = await viewModel.ShowAsync(second.Id, second.Name);
        gate.SetResult();
        var slowResult = await slow;

        Assert.Equal(ShowResult.Shown, result);
        Assert.Equal(ShowResult.Superseded, slowResult);
        Assert.False(viewModel.SortByDate);
        Assert.True(viewModel.CanReorder);
    }

    [Fact]
    public async Task ResortAsync_FaelligkeitGeaendert_SortiertZeilenNeuOhneNeuaufbau()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        var second = await fixture.TaskService.AddAsync(list.Id, "B", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);
        await viewModel.ToggleSortCommand.ExecuteAsync(null);
        var rowB = viewModel.Items[1];

        await fixture.TaskService.SetDueAsync(second.Id, new DateOnly(2027, 1, 1), null, _none);
        await viewModel.ResortAsync();

        Assert.Equal(["B", "A"], viewModel.Items.Select(item => item.Title));
        Assert.Same(rowB, viewModel.Items[0]);
    }
}
