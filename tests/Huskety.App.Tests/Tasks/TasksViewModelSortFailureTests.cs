using Huskety.App.Application.Notes;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class TasksViewModelSortFailureTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task ToggleSortCommand_ListeWaehrendLadenGewechselt_UeberschreibtSortierDerNeuenListeNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(first.Id, first.Name);
        var reached = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        gated.AfterLoad = () =>
        {
            reached.TrySetResult();
            return Task.CompletedTask;
        };
        var gate = gated.HoldLoad(first.Id);

        var toggle = viewModel.ToggleSortCommand.ExecuteAsync(null);
        await reached.Task;
        await viewModel.ShowAsync(second.Id, second.Name);
        gate.SetResult();
        await toggle;

        Assert.False(viewModel.SortByDate);
        Assert.True(viewModel.CanReorder);
        Assert.Equal(second.Name, viewModel.ListName);
    }

    [Fact]
    public async Task ToggleSortCommand_NotizSpeichernScheitertBeimNeuladen_NimmtUmschaltenZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        var notes = new FailingNoteService();
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated, notes);
        await viewModel.ShowAsync(list.Id, list.Name);
        await viewModel.Items[0].Note!.ToggleOpenCommand.ExecuteAsync(null);
        gated.AfterLoad = () =>
        {
            viewModel.Items[0].Note!.Text = "Entwurf";
            notes.FailSave = true;
            return Task.CompletedTask;
        };

        await viewModel.ToggleSortCommand.ExecuteAsync(null);

        Assert.True(viewModel.SortFailed);
        Assert.False(viewModel.SortByDate);
        Assert.False(await fixture.TaskService.GetSortByDateAsync(list.Id, _none));
    }

    [Fact]
    public async Task ReorderAsync_SpeichernScheitert_MeldetSortFailedUndBehaeltReihenfolge()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        await fixture.TaskService.AddAsync(list.Id, "B", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailReorder = true };
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.ReorderAsync(viewModel.Items[1], 0);

        Assert.True(viewModel.SortFailed);
        Assert.Equal(["A", "B"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task ShowAsync_SortierungLesenScheitert_SperrtZiehenUndMeldetSortFailed()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailSortRead = true };
        var viewModel = new TasksViewModel(gated);

        await viewModel.ShowAsync(list.Id, list.Name);

        Assert.True(viewModel.SortFailed);
        Assert.False(viewModel.CanReorder);
    }

    private sealed class FailingNoteService : INoteService
    {
        public bool FailSave { get; set; }

        public Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken) => Task.FromResult(string.Empty);

        public Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken) =>
            FailSave ? throw new InvalidOperationException("Speichern scheitert.") : Task.FromResult(true);
    }
}
