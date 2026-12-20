using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class TasksViewModelLoadRaceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task ShowAsync_AufgabeWaehrendLadenGeloescht_FuegtSieNichtWiederEin()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Eins", _none);
        await fixture.TaskService.AddAsync(list.Id, "Zwei", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var doomed = viewModel.Items.First();
        var gate = gated.HoldLoad(list.Id);

        var reload = viewModel.ShowAsync(list.Id, list.Name);
        await doomed.DeleteCommand.ExecuteAsync(null);
        gate.SetResult();
        await reload;

        Assert.Equal(["Zwei"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task ShowAsync_AufgabeWaehrendLadenUmbenannt_ZeigtNeuenTitel()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Alt", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();
        var gate = gated.HoldLoad(list.Id);

        var reload = viewModel.ShowAsync(list.Id, list.Name);
        item.EditTitle = "Neu";
        await item.CommitRenameCommand.ExecuteAsync(null);
        gate.SetResult();
        await reload;

        Assert.Equal(["Neu"], viewModel.Items.Select(shown => shown.Title));
    }

    [Fact]
    public async Task ShowAsync_AufgabeWaehrendLadenAbgehakt_ZeigtNeuenStatus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();
        var gate = gated.HoldLoad(list.Id);

        var reload = viewModel.ShowAsync(list.Id, list.Name);
        item.IsCompleted = true;
        await item.ToggleCommand.ExecuteAsync(null);
        gate.SetResult();
        await reload;

        Assert.True(viewModel.Items.Single().IsCompleted);
    }

    [Fact]
    public async Task ShowAsync_LoeschenLaeuftNochBeiLadeende_LaedtNachDemLoeschenNeu()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Eins", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var doomed = viewModel.Items.Single();
        var deleteGate = gated.HoldDelete(doomed.Id);

        var deleting = doomed.DeleteCommand.ExecuteAsync(null);
        await viewModel.ShowAsync(list.Id, list.Name);
        deleteGate.SetResult();
        await deleting;

        Assert.Empty(viewModel.Items);
    }

    [Fact]
    public async Task AddCommand_DoppelterAufrufWaehrendSpeichern_LegtNurEineAufgabeAn()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var gate = gated.HoldAdd(list.Id);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        viewModel.NewTitle = "Milch";

        var first = viewModel.AddCommand.ExecuteAsync(null);
        var second = viewModel.AddCommand.ExecuteAsync(null);
        gate.SetResult();
        await first;
        await second;

        Assert.Equal(1, gated.AddCalls);
        Assert.Equal(["Milch"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task ShowAsync_AenderungenUeberLadelimitHinaus_LaedtNachDemLimitNeu()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Alt", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();
        var renames = 0;
        gated.AfterLoad = async () =>
        {
            if (renames >= 10)
            {
                return;
            }

            item.EditTitle = $"Titel {++renames}";
            await item.CommitRenameCommand.ExecuteAsync(null);
        };

        await viewModel.ShowAsync(list.Id, list.Name);
        await Task.Delay(200, TestContext.Current.CancellationToken);

        Assert.Equal("Titel 10", viewModel.Items.Single().Title);
    }
}
