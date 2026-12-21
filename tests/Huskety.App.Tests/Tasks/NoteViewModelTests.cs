using Huskety.App.Application.Notes;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class NoteViewModelTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Theory]
    [InlineData("https://example.org/a", true)]
    [InlineData("http://example.org", true)]
    [InlineData("mailto:a@example.org", true)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("file:///etc/passwd", false)]
    [InlineData("relativ/pfad", false)]
    [InlineData(null, false)]
    public void TryParse_Adresse_ErlaubtNurWebUndMail(string? target, bool allowed) =>
        Assert.Equal(allowed, NoteLinks.TryParse(target) is not null);

    [Fact]
    public async Task OpenAsync_ErlaubterLink_WirdGeoeffnet()
    {
        var opened = new List<Uri>();
        Task Launch(Uri uri)
        {
            opened.Add(uri);
            return Task.CompletedTask;
        }

        await NoteLinks.OpenAsync("https://example.org", Launch);
        await NoteLinks.OpenAsync("javascript:alert(1)", Launch);

        Assert.Equal(["https://example.org/"], opened.Select(uri => uri.ToString()));
    }

    [Fact]
    public async Task ToggleOpenCommand_TextEingegebenUndZugeklappt_SpeichertUndMeldetNotiz()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        bool? reported = null;
        var note = new NoteViewModel(task.Id, fixture.NoteService, has => reported = has);

        await note.ToggleOpenCommand.ExecuteAsync(null);
        note.Text = "Hallo";
        await note.ToggleOpenCommand.ExecuteAsync(null);

        Assert.True(reported);
        Assert.False(note.IsOpen);
        Assert.Equal("Hallo", await fixture.NoteService.GetAsync(task.Id, _none));
    }

    [Fact]
    public async Task TogglePreviewCommand_AusDemBearbeiten_SpeichertUndZeigtVorschau()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        var note = new NoteViewModel(task.Id, fixture.NoteService, _ => { });
        await note.ToggleOpenCommand.ExecuteAsync(null);

        note.Text = "*kursiv*";
        await note.TogglePreviewCommand.ExecuteAsync(null);

        Assert.True(note.IsPreview);
        Assert.Equal("*kursiv*", await fixture.NoteService.GetAsync(task.Id, _none));
    }

    [Fact]
    public async Task SaveCommand_UnbekannteAufgabe_MeldetFehlerUndBehaeltText()
    {
        using var fixture = await ListFixture.CreateAsync();
        var note = new NoteViewModel(Guid.NewGuid(), fixture.NoteService, _ => { });
        note.Text = "x";

        await note.SaveCommand.ExecuteAsync(null);

        Assert.True(note.Failed);
        Assert.Equal("x", note.Text);
    }

    [Fact]
    public async Task SaveCommand_ParalleleSpeicherungen_LaufenNacheinanderUndEndenMitNeuemText()
    {
        var service = new SlowNoteService();
        var reported = new List<bool>();
        var note = new NoteViewModel(Guid.NewGuid(), service, reported.Add) { Text = "eins" };

        var first = note.SaveCommand.ExecuteAsync(null);
        note.Text = "zwei";
        var second = note.SaveCommand.ExecuteAsync(null);
        service.Release();
        await Task.WhenAll(first, second);

        Assert.Equal(["eins", "zwei"], service.Saved);
        Assert.Equal(1, service.MaxConcurrent);
        Assert.Equal([true, true], reported);
    }

    [Fact]
    public void MaxLength_EntsprichtDemDienst() =>
        Assert.Equal(INoteService.MaxLength, new NoteViewModel(Guid.NewGuid(), null!, _ => { }).MaxLength);

    private sealed class SlowNoteService : INoteService
    {
        private readonly TaskCompletionSource _gate = new();
        private int _running;

        public List<string> Saved { get; } = [];

        public int MaxConcurrent { get; private set; }

        public void Release() => _gate.TrySetResult();

        public Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken) => Task.FromResult(string.Empty);

        public async Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken)
        {
            MaxConcurrent = Math.Max(MaxConcurrent, ++_running);
            await _gate.Task;
            await Task.Yield();
            Saved.Add(text);
            _running--;
            return true;
        }
    }
}
