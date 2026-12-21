using Huskety.App.Application.Notes;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class NoteFlushRaceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task ShowAsync_NotizWaehrendFlushDerAnderenGeaendert_SpeichertNeuerenEntwurf()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var first = await fixture.TaskService.AddAsync(list.Id, "A", _none);
        var second = await fixture.TaskService.AddAsync(list.Id, "B", _none);
        var notes = new DelayedNoteService(fixture.NoteService, second.Id);
        var viewModel = new TasksViewModel(fixture.TaskService, notes);
        await viewModel.ShowAsync(list.Id, list.Name);
        var noteA = viewModel.Items.Single(item => item.Id == first.Id).Note!;
        var noteB = viewModel.Items.Single(item => item.Id == second.Id).Note!;
        await noteA.ToggleOpenCommand.ExecuteAsync(null);
        await noteB.ToggleOpenCommand.ExecuteAsync(null);
        noteA.Text = "A alt";
        noteB.Text = "B alt";

        var showing = viewModel.ShowAsync(other.Id, other.Name);
        await notes.DelayedSaveStarted.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        noteA.Text = "A neu";
        notes.Release();
        await showing;

        Assert.Equal("A neu", await fixture.NoteService.GetAsync(first.Id, _none));
        Assert.Equal("B alt", await fixture.NoteService.GetAsync(second.Id, _none));
    }

    [Fact]
    public async Task Selected_SchnellerWechselMitAbgeloestenAnfragen_BehaeltLetzteAuswahl()
    {
        using var fixture = await ListFixture.CreateAsync();
        var a = await fixture.Service.CreateAsync("A", _none);
        var b = await fixture.Service.CreateAsync("B", _none);
        var task = await fixture.TaskService.AddAsync(a.Id, "Aufgabe", _none);
        var notes = new DelayedNoteService(fixture.NoteService, task.Id);
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var tasks = new TasksViewModel(fixture.TaskService, notes);
        _ = new MainViewModel(lists, tasks);
        var itemA = lists.Items.Single(item => item.Id == a.Id);
        var itemB = lists.Items.Single(item => item.Id == b.Id);
        lists.Selected = itemA;
        await WaitForListAsync(tasks, a.Name);
        await tasks.Items[0].Note!.ToggleOpenCommand.ExecuteAsync(null);
        tasks.Items[0].Note!.Text = "Entwurf";

        lists.Selected = itemB;
        await notes.DelayedSaveStarted.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
        lists.Selected = itemA;
        lists.Selected = itemB;
        notes.Release();
        await WaitForListAsync(tasks, b.Name);

        Assert.Same(itemB, lists.Selected);
        Assert.Equal(b.Name, tasks.ListName);
    }

    private static async Task WaitForListAsync(TasksViewModel tasks, string name)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (tasks.ListName != name)
        {
            await Task.Delay(10, timeout.Token);
        }

        await Task.Delay(100, timeout.Token);
    }

    private sealed class DelayedNoteService(INoteService inner, Guid delayedTaskId) : INoteService
    {
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public Task DelayedSaveStarted => _started.Task;

        public void Release() => _gate.TrySetResult();

        public Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken) =>
            inner.GetAsync(taskId, cancellationToken);

        public async Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken)
        {
            if (taskId == delayedTaskId)
            {
                _started.TrySetResult();
                await _gate.Task;
            }

            return await inner.SaveAsync(taskId, text, cancellationToken);
        }
    }
}
