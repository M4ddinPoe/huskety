using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests.Tasks;

public sealed class TasksViewModelTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task AddCommand_TitelEingegeben_LegtAufgabeAnUndLeertDasFeld()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        viewModel.NewTitle = "Milch";
        await viewModel.AddCommand.ExecuteAsync(null);
        viewModel.NewTitle = "Brot";
        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal(["Milch", "Brot"], viewModel.Items.Select(item => item.Title));
        Assert.Equal(string.Empty, viewModel.NewTitle);
    }

    [Fact]
    public async Task ShowAsync_Listenwechsel_SpeichertOffeneNotiz()
    {
        using var fixture = await ListFixture.CreateAsync();
        var first = await fixture.Service.CreateAsync("Eins", _none);
        var second = await fixture.Service.CreateAsync("Zwei", _none);
        var task = await fixture.TaskService.AddAsync(first.Id, "Aufgabe", _none);
        var viewModel = new TasksViewModel(fixture.TaskService, fixture.NoteService);
        await viewModel.ShowAsync(first.Id, first.Name);
        var note = viewModel.Items[0].Note!;
        await note.ToggleOpenCommand.ExecuteAsync(null);
        note.Text = "Nicht gespeichert";

        await viewModel.ShowAsync(second.Id, second.Name);

        Assert.Equal("Nicht gespeichert", await fixture.NoteService.GetAsync(task.Id, _none));
    }

    [Fact]
    public async Task AddCommand_LeererTitel_KannNichtAusgefuehrtWerden()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        viewModel.NewTitle = "  ";

        Assert.False(viewModel.AddCommand.CanExecute(null));
    }

    [Fact]
    public async Task AddCommand_NeueAufgabe_MeldetNeueAnzahl()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        var counts = new List<int>();
        viewModel.CountChanged += (_, count) => counts.Add(count);
        await viewModel.ShowAsync(list.Id, list.Name);

        viewModel.NewTitle = "Milch";
        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal([0, 1], counts);
    }

    [Fact]
    public async Task ToggleCommand_Abhaken_IstNachNeuladenErledigtUndLaesstSichZuruecknehmen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();

        item.IsCompleted = true;
        await item.ToggleCommand.ExecuteAsync(null);
        await viewModel.ShowAsync(list.Id, list.Name);
        var reloaded = viewModel.Items.Single();
        var wasDone = reloaded.IsCompleted;
        reloaded.IsCompleted = false;
        await reloaded.ToggleCommand.ExecuteAsync(null);
        await viewModel.ShowAsync(list.Id, list.Name);

        Assert.True(wasDone);
        Assert.False(viewModel.Items.Single().IsCompleted);
    }

    [Fact]
    public async Task CommitRenameCommand_NeuerTitel_BenenntUmUndBeendetBearbeitung()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);
        var item = viewModel.Items.Single();

        item.BeginRenameCommand.Execute(null);
        item.EditTitle = " Hafermilch ";
        await item.CommitRenameCommand.ExecuteAsync(null);

        Assert.Equal("Hafermilch", item.Title);
        Assert.False(item.IsEditing);
        Assert.Equal("Hafermilch", (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Single().Title);
    }

    [Fact]
    public async Task DeleteCommand_Aufgabe_EntferntSieAusListeUndSpeicher()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var viewModel = new TasksViewModel(fixture.TaskService);
        await viewModel.ShowAsync(list.Id, list.Name);

        await viewModel.Items.Single().DeleteCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.Items);
        Assert.True(viewModel.IsEmpty);
        Assert.Empty(await fixture.TaskService.GetTasksAsync(list.Id, _none));
    }
}
