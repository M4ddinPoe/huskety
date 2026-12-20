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
        Assert.Equal([(b.Id, 0)], counts);
        Assert.Single(await fixture.TaskService.GetTasksAsync(a.Id, _none));
    }

    [Fact]
    public async Task AddCommand_SpeichernSchlaegtFehl_BehaeltDenTitel()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var gated = new GatedTaskService(fixture.TaskService) { FailAdd = true };
        var viewModel = new TasksViewModel(gated);
        await viewModel.ShowAsync(list.Id, list.Name);
        viewModel.NewTitle = "Milch";

        await Assert.ThrowsAsync<InvalidOperationException>(() => viewModel.AddCommand.ExecuteAsync(null));

        Assert.Equal("Milch", viewModel.NewTitle);
        Assert.Empty(viewModel.Items);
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
