using Huskety.App.Application.Notes;
using Huskety.App.Application.Tasks;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class NoteLockAndLoadTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task MoveTaskAsync_WaehrendDesVerschiebens_IstNotizGesperrtUndDanachFrei()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        var spy = new SpyTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(spy, fixture.NoteService);
        await viewModel.ShowAsync(list.Id, list.Name);
        var note = viewModel.Items[0].Note!;
        spy.OnMove = () => note.IsLocked;

        await viewModel.MoveTaskAsync(task.Id, other.Id);

        Assert.True(spy.LockedDuringMove);
        Assert.False(note.IsLocked);
    }

    [Fact]
    public async Task DeleteCommand_Scheitert_GibtNotizWiederFrei()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        var spy = new SpyTaskService(fixture.TaskService) { FailDelete = true };
        var viewModel = new TasksViewModel(spy, fixture.NoteService);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items[0];

        await item.DeleteCommand.ExecuteAsync(null);

        Assert.True(item.SaveFailed);
        Assert.False(item.Note!.IsLocked);
    }

    [Fact]
    public async Task ShowAsync_VonNeuererAnfrageAbgeloest_MeldetAbgeloest()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var spy = new SpyTaskService(fixture.TaskService) { LoadGate = gate.Task };
        var viewModel = new TasksViewModel(spy, fixture.NoteService);

        var superseded = viewModel.ShowAsync(first.Id, first.Name);
        spy.LoadGate = null;
        var current = viewModel.ShowAsync(second.Id, second.Name);
        gate.SetResult();

        Assert.Equal(ShowResult.Superseded, await superseded);
        Assert.Equal(ShowResult.Shown, await current);
        Assert.Equal(second.Name, viewModel.ListName);
    }

    [Fact]
    public async Task ToggleOpenCommand_LadenScheitert_ZeigtSichtbarenLadefehler()
    {
        var note = new NoteViewModel(Guid.NewGuid(), new FailingLoadNoteService(), _ => { });

        await note.ToggleOpenCommand.ExecuteAsync(null);

        Assert.True(note.LoadFailed);
        Assert.False(note.IsOpen);
    }

    private sealed class FailingLoadNoteService : INoteService
    {
        public Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Laden scheitert.");

        public Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken) =>
            Task.FromResult(true);
    }

    private sealed class SpyTaskService(ITaskService inner) : ITaskService
    {
        public Func<bool>? OnMove { get; set; }

        public bool LockedDuringMove { get; private set; }

        public bool FailDelete { get; init; }

        public Task? LoadGate { get; set; }

        public async Task<IReadOnlyList<TaskDto>> GetTasksAsync(Guid listId, CancellationToken cancellationToken)
        {
            if (LoadGate is { } gate)
            {
                await gate;
            }

            return await inner.GetTasksAsync(listId, cancellationToken);
        }

        public Task<TaskDto> AddAsync(Guid listId, string title, CancellationToken cancellationToken) =>
            inner.AddAsync(listId, title, cancellationToken);

        public Task RenameAsync(Guid id, string title, CancellationToken cancellationToken) =>
            inner.RenameAsync(id, title, cancellationToken);

        public Task SetCompletedAsync(Guid id, bool completed, CancellationToken cancellationToken) =>
            inner.SetCompletedAsync(id, completed, cancellationToken);

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken) =>
            FailDelete ? throw new InvalidOperationException("Loeschen scheitert.") : inner.DeleteAsync(id, cancellationToken);

        public Task MoveAsync(Guid id, Guid targetListId, CancellationToken cancellationToken)
        {
            LockedDuringMove = OnMove?.Invoke() ?? false;
            return inner.MoveAsync(id, targetListId, cancellationToken);
        }

        public Task<DueDto> SetDueAsync(Guid id, DateOnly? day, TimeOnly? clock, CancellationToken cancellationToken) =>
            inner.SetDueAsync(id, day, clock, cancellationToken);

        public Task<bool> GetSortByDateAsync(Guid listId, CancellationToken cancellationToken) =>
            inner.GetSortByDateAsync(listId, cancellationToken);

        public Task SetSortByDateAsync(Guid listId, bool byDate, CancellationToken cancellationToken) =>
            inner.SetSortByDateAsync(listId, byDate, cancellationToken);

        public Task<bool> GetCompletedExpandedAsync(Guid listId, CancellationToken cancellationToken) =>
            inner.GetCompletedExpandedAsync(listId, cancellationToken);

        public Task SetCompletedExpandedAsync(Guid listId, bool expanded, CancellationToken cancellationToken) =>
            inner.SetCompletedExpandedAsync(listId, expanded, cancellationToken);

        public Task ReorderAsync(Guid id, int newIndex, CancellationToken cancellationToken) =>
            inner.ReorderAsync(id, newIndex, cancellationToken);
    }
}
