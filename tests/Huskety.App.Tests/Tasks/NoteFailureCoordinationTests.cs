using Huskety.App.Application.Notes;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class NoteFailureCoordinationTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task ToggleOpenCommand_ZweimalSchnellOeffnen_LaedtNurEinmalUndBehaeltEntwurf()
    {
        var service = new FakeNoteService { GateGet = true };
        var note = new NoteViewModel(Guid.NewGuid(), service, _ => { });

        var first = note.ToggleOpenCommand.ExecuteAsync(null);
        var second = note.ToggleOpenCommand.ExecuteAsync(null);
        service.ReleaseGet();
        await Task.WhenAll(first, second);
        note.Text = "Entwurf";

        Assert.Equal(1, service.GetCalls);
        Assert.True(note.IsOpen);
        Assert.Equal("Entwurf", note.Text);
    }

    [Fact]
    public async Task Selected_FlushScheitert_SetztAuswahlAufAngezeigteListeZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        await fixture.TaskService.AddAsync(first.Id, "Aufgabe", _none);
        var notes = new FakeNoteService();
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var tasks = new TasksViewModel(fixture.TaskService, notes);
        _ = new MainViewModel(lists, tasks);
        lists.Selected = lists.AllLists.Single(list => list.Id == first.Id);
        await WaitForAsync(() => tasks.Items.Count == 1);
        await tasks.Items[0].Note!.ToggleOpenCommand.ExecuteAsync(null);
        tasks.Items[0].Note!.Text = "Entwurf";
        notes.FailSave = true;

        lists.Selected = lists.AllLists.Single(list => list.Id == second.Id);
        await WaitForAsync(() => lists.Selected?.Id == first.Id);

        Assert.Equal(first.Id, lists.Selected?.Id);
        Assert.Equal(first.Name, tasks.ListName);
        Assert.Single(tasks.Items);
    }

    [Fact]
    public async Task Selected_DetailsSchliessenFlushScheitert_OeffnetDetailsWiederMitEntwurf()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Eins", _none);
        await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        var notes = new FakeNoteService();
        var tasks = new TasksViewModel(fixture.TaskService, notes);
        await tasks.ShowAsync(list.Id, list.Name);
        var item = tasks.Items[0];
        tasks.Selected = item;
        await item.Note!.OpenAsync();
        item.Note.Text = "Entwurf";
        notes.FailSave = true;

        tasks.Selected = null;
        await WaitForAsync(() => tasks.Selected is not null);

        Assert.Same(item, tasks.Selected);
        Assert.True(item.Note.Failed);
        Assert.Equal("Entwurf", item.Note.Text);
    }

    private static async Task WaitForAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }
    }

    private sealed class FakeNoteService : INoteService
    {
        private readonly TaskCompletionSource _getGate = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool GateGet { get; set; }

        public bool FailSave { get; set; }

        public int GetCalls { get; private set; }

        public void ReleaseGet() => _getGate.TrySetResult();

        public async Task<string> GetAsync(Guid taskId, CancellationToken cancellationToken)
        {
            GetCalls++;
            if (GateGet)
            {
                await _getGate.Task;
            }

            return string.Empty;
        }

        public Task<bool> SaveAsync(Guid taskId, string text, CancellationToken cancellationToken) =>
            FailSave ? throw new InvalidOperationException("Speichern scheitert.") : Task.FromResult(true);
    }
}
