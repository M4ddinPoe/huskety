using Huskety.App.Application.Lists;
using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class TasksViewModelRaceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task ShowAsync_SchnellerListenwechsel_ZeigtNurAufgabenDerAktuellenListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var a = await fixture.Service.CreateAsync("A", _none);
        var b = await fixture.Service.CreateAsync("B", _none);
        await fixture.TaskService.AddAsync(a.Id, "Aus A", _none);
        await fixture.TaskService.AddAsync(b.Id, "Aus B", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var gate = gated.HoldLoad(a.Id);
        var counts = new List<(Guid, int)>();
        var viewModel = new TasksViewModel(gated);
        viewModel.CountChanged += (id, count) => counts.Add((id, count));

        var slowLoad = viewModel.ShowAsync(a.Id, a.Name);
        await viewModel.ShowAsync(b.Id, b.Name);
        gate.SetResult();
        await slowLoad;

        Assert.Equal(["Aus B"], viewModel.Items.Select(item => item.Title));
        Assert.Equal([(b.Id, 1)], counts);
    }

    [Fact]
    public async Task ToggleCommand_SpeichernScheitert_SetztHaekchenZurueckUndMeldetFehler()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("A", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailSetCompleted = true };
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();

        item.IsCompleted = true;
        await item.ToggleCommand.ExecuteAsync(null);

        Assert.False(item.IsCompleted);
        Assert.True(item.SaveFailed);
    }

    [Fact]
    public async Task ToggleCommand_ZweiterKlickWaehrendSpeichern_SpeichertEndzustand()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("A", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();
        var gate = gated.HoldSetCompleted(item.Id);

        item.IsCompleted = true;
        var first = item.ToggleCommand.ExecuteAsync(null);
        item.IsCompleted = false;
        await item.ToggleCommand.ExecuteAsync(null);
        gate.SetResult();
        await first;

        Assert.False(item.IsCompleted);
        Assert.False((await fixture.TaskService.GetTasksAsync(list.Id, _none)).Single().Completed);
    }

    [Fact]
    public async Task AddCommand_ListenwechselWaehrendSpeichern_FuegtNichtInNeueListeEin()
    {
        using var fixture = await ListFixture.CreateAsync();
        var a = await fixture.Service.CreateAsync("A", _none);
        var b = await fixture.Service.CreateAsync("B", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var gate = gated.HoldAdd(a.Id);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(a.Id, a.Name);
        viewModel.NewTitle = "Milch";
        var counts = new List<(Guid, int)>();
        viewModel.CountChanged += (id, count) => counts.Add((id, count));

        var adding = viewModel.AddCommand.ExecuteAsync(null);
        await viewModel.ShowAsync(b.Id, b.Name);
        gate.SetResult();
        await adding;

        Assert.Empty(viewModel.Items);
        Assert.Equal([(b.Id, 0), (a.Id, 1)], counts);
        Assert.Single(await fixture.TaskService.GetTasksAsync(a.Id, _none));
    }

    [Fact]
    public async Task DeleteCommand_ListenwechselWaehrendLoeschen_MeldetZaehlerDerAltenListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var a = await fixture.Service.CreateAsync("A", _none);
        var b = await fixture.Service.CreateAsync("B", _none);
        await fixture.TaskService.AddAsync(a.Id, "Eins", _none);
        await fixture.TaskService.AddAsync(a.Id, "Zwei", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(a.Id, a.Name);
        var item = viewModel.Items.First();
        var gate = gated.HoldDelete(item.Id);
        var counts = new List<(Guid, int)>();
        viewModel.CountChanged += (id, count) => counts.Add((id, count));

        var deleting = item.DeleteCommand.ExecuteAsync(null);
        await viewModel.ShowAsync(b.Id, b.Name);
        gate.SetResult();
        await deleting;

        Assert.Equal([(b.Id, 0), (a.Id, 1)], counts);
    }

    [Fact]
    public async Task ShowAsync_GrosseListe_ZeigtJedeAufgabeEinmal()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        for (var i = 0; i < 50; i++)
        {
            await fixture.TaskService.AddAsync(list.Id, $"Aufgabe {i}", _none);
        }

        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        Assert.Equal(50, viewModel.Items.Select(item => item.Id).Distinct().Count());
    }

    [Fact]
    public async Task AddCommand_ReloadWaehrendSpeichern_ZeigtGespeicherteAufgabe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var gate = gated.HoldAdd(list.Id);
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        viewModel.NewTitle = "Milch";

        var adding = viewModel.AddCommand.ExecuteAsync(null);
        await viewModel.ShowAsync(list.Id, list.Name);
        gate.SetResult();
        await adding;

        Assert.Equal(["Milch"], viewModel.Items.Select(item => item.Title));
    }

    [Fact]
    public async Task CommitRenameCommand_TitelAendertSichWaehrendSpeichern_ZeigtGespeichertenTitel()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Alt", _none);
        var gated = new GatedTaskService(fixture.TaskService);
        var gate = gated.HoldRename(task.Id);
        var item = new TaskItemViewModel(task, gated, _ => Task.CompletedTask);
        item.EditTitle = "Neu";

        var renaming = item.CommitRenameCommand.ExecuteAsync(null);
        item.EditTitle = "Noch neuer";
        gate.SetResult();
        await renaming;

        var saved = (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Single();
        Assert.Equal(saved.Title, item.Title);
        Assert.Equal("Neu", item.Title);
    }

    [Fact]
    public async Task Dispose_EditorVerworfen_ReagiertNichtMehrAufTaskCount()
    {
        using var fixture = await ListFixture.CreateAsync();
        var item = new ListItemViewModel(new ListDto(Guid.NewGuid(), "Liste", "#FFFFFF", "list", 1));
        var editor = new ListEditorViewModel(item, fixture.Service, [new FolderChoice(null, "-")], (_, _) => Task.CompletedTask, _ => Task.CompletedTask);
        var changed = new List<string?>();
        editor.PropertyChanged += (_, args) => changed.Add(args.PropertyName);

        editor.Dispose();
        item.TaskCount = 5;

        Assert.Empty(changed);
    }

    [Fact]
    public async Task AddCommand_SpeichernSchlaegtFehl_BehaeltDenTitelUndMeldetFehler()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailAdd = true };
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        viewModel.NewTitle = "Milch";

        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal("Milch", viewModel.NewTitle);
        Assert.Empty(viewModel.Items);
        Assert.True(viewModel.AddFailed);
    }

    [Fact]
    public async Task CommitRenameCommand_SpeichernSchlaegtFehl_BleibtImBearbeitenUndMeldetFehler()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailRename = true };
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();
        item.BeginRenameCommand.Execute(null);
        item.EditTitle = "Brot";

        await item.CommitRenameCommand.ExecuteAsync(null);

        Assert.True(item.IsEditing);
        Assert.True(item.SaveFailed);
        Assert.Equal("Milch", item.Title);
    }

    [Fact]
    public async Task DeleteCommand_SpeichernSchlaegtFehl_BehaeltDieAufgabeUndMeldetFehler()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailDelete = true };
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();

        await item.DeleteCommand.ExecuteAsync(null);

        Assert.Single(viewModel.Items);
        Assert.True(item.SaveFailed);
    }

    [Fact]
    public async Task DeleteQuestion_AnzahlAendertSich_WirdAktualisiert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var item = new ListItemViewModel(new ListDto(Guid.NewGuid(), "Liste", "#FFFFFF", "list", 1));
        var editor = new ListEditorViewModel(item, fixture.Service, [new FolderChoice(null, "-")], (_, _) => Task.CompletedTask, _ => Task.CompletedTask);
        var changed = new List<string?>();
        editor.PropertyChanged += (_, args) => changed.Add(args.PropertyName);
        var before = editor.DeleteQuestion;

        item.TaskCount = 5;

        Assert.Contains(nameof(ListEditorViewModel.DeleteQuestion), changed);
        Assert.NotEqual(before, editor.DeleteQuestion);
    }
}
