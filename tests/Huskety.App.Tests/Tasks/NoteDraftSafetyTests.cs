using Huskety.App.Application.Notes;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class NoteDraftSafetyTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task SaveAsync_ZweiAktiveNotizenUndLeer_LoeschtAlle()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        await fixture.Notes.SaveAsync(Huskety.Domain.Todos.Note.Create(task.Id, "eins", fixture.Clock), _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Notes.SaveAsync(Huskety.Domain.Todos.Note.Create(task.Id, "zwei", fixture.Clock), _none);

        var hasNote = await fixture.NoteService.SaveAsync(task.Id, " ", _none);

        Assert.False(hasNote);
        Assert.Equal(string.Empty, await fixture.NoteService.GetAsync(task.Id, _none));
        Assert.All(await fixture.Notes.ListByTaskAsync(task.Id, _none), note => Assert.True(note.Deleted.Value));
    }

    [Fact]
    public async Task SaveAsync_ZweiAktiveNotizenUndText_BehaeltNurEineAktiv()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        await fixture.Notes.SaveAsync(Huskety.Domain.Todos.Note.Create(task.Id, "eins", fixture.Clock), _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Notes.SaveAsync(Huskety.Domain.Todos.Note.Create(task.Id, "zwei", fixture.Clock), _none);

        await fixture.NoteService.SaveAsync(task.Id, "neu", _none);

        var active = (await fixture.Notes.ListByTaskAsync(task.Id, _none)).Where(note => !note.Deleted.Value).ToList();
        Assert.Equal("neu", Assert.Single(active).Text.Value);
    }

    [Fact]
    public async Task ToggleOpenCommand_TextAendertSichBeimSpeichern_SpeichertNeuerenStandVorDemZuklappen()
    {
        var service = new GatedNoteService();
        var note = new NoteViewModel(Guid.NewGuid(), service, _ => { });
        await note.ToggleOpenCommand.ExecuteAsync(null);
        note.Text = "zwei";

        var closing = note.ToggleOpenCommand.ExecuteAsync(null);
        await service.FirstSaveStarted;
        note.Text = "drei";
        service.Release();
        await closing;

        Assert.Equal("drei", service.Saved[^1]);
        Assert.False(note.IsOpen);
    }

    [Fact]
    public async Task TogglePreviewCommand_TextAendertSichBeimSpeichern_SpeichertNeuerenStand()
    {
        var service = new GatedNoteService();
        var note = new NoteViewModel(Guid.NewGuid(), service, _ => { });
        await note.ToggleOpenCommand.ExecuteAsync(null);
        note.Text = "zwei";

        var preview = note.TogglePreviewCommand.ExecuteAsync(null);
        await service.FirstSaveStarted;
        note.Text = "drei";
        service.Release();
        await preview;

        Assert.Equal("drei", service.Saved[^1]);
        Assert.True(note.IsPreview);
    }

    [Fact]
    public async Task ShowAsync_FlushScheitert_BehaeltAufgabenUndEntwurf()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        await fixture.TaskService.AddAsync(first.Id, "Aufgabe", _none);
        var notes = new GatedNoteService(fixture.NoteService);
        var viewModel = new TasksViewModel(fixture.TaskService, notes);
        await viewModel.ShowAsync(first.Id, first.Name);
        var note = viewModel.Items[0].Note!;
        await note.ToggleOpenCommand.ExecuteAsync(null);
        note.Text = "Entwurf";
        notes.FailSave = true;

        await viewModel.ShowAsync(second.Id, second.Name);

        Assert.Single(viewModel.Items);
        Assert.Equal("Entwurf", note.Text);
        Assert.True(note.Failed);
    }

    [Fact]
    public async Task MoveTaskAsync_UngespeicherteNotiz_WirdVorDemEntfernenGespeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        var viewModel = new TasksViewModel(fixture.TaskService, fixture.NoteService);
        await viewModel.ShowAsync(list.Id, list.Name);
        var note = viewModel.Items[0].Note!;
        await note.ToggleOpenCommand.ExecuteAsync(null);
        note.Text = "Nicht gespeichert";

        await viewModel.MoveTaskAsync(task.Id, other.Id);

        Assert.Empty(viewModel.Items);
        Assert.Equal("Nicht gespeichert", await fixture.NoteService.GetAsync(task.Id, _none));
    }

    [Fact]
    public async Task MoveTaskAsync_FlushScheitert_VerschiebtAufgabeNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        var notes = new GatedNoteService(fixture.NoteService);
        var viewModel = new TasksViewModel(fixture.TaskService, notes);
        await viewModel.ShowAsync(list.Id, list.Name);
        var note = viewModel.Items[0].Note!;
        await note.ToggleOpenCommand.ExecuteAsync(null);
        note.Text = "Entwurf";
        notes.FailSave = true;

        await viewModel.MoveTaskAsync(task.Id, other.Id);

        Assert.Single(viewModel.Items);
        Assert.True(viewModel.Items[0].SaveFailed);
        Assert.Equal("Entwurf", note.Text);
        Assert.Equal(list.Id, (await fixture.Tasks.FindAsync(task.Id, _none))!.ListId.Value);
    }

    private sealed class GatedNoteService(INoteService? inner = null) : INoteService
    {
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _started = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public List<string> Saved { get; } = [];

        public bool FailSave { get; set; }

        public Task FirstSaveStarted => _started.Task;

        public void Release() => _gate.TrySetResult();

        public Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken) =>
            inner?.GetAsync(taskId, cancellationToken) ?? Task.FromResult(string.Empty);

        public async Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken)
        {
            if (FailSave)
            {
                throw new InvalidOperationException("Speichern scheitert.");
            }

            if (inner is not null)
            {
                return await inner.SaveAsync(taskId, text, cancellationToken);
            }

            _started.TrySetResult();
            await _gate.Task;
            Saved.Add(text);
            return true;
        }
    }
}
