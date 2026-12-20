using Huskety.App.ViewModels.Lists;

namespace Huskety.App.Tests.Lists;

public sealed class FolderViewModelTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<ListsViewModel> LoadedAsync(ListFixture fixture)
    {
        var viewModel = new ListsViewModel(fixture.Service, fixture.Folders);
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }

    [Fact]
    public async Task AddFolderCommand_NameEingegeben_ZeigtOrdnerAn()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = await LoadedAsync(fixture);
        viewModel.NewFolderName = "Arbeit";

        await viewModel.AddFolderCommand.ExecuteAsync(null);

        Assert.Equal("Arbeit", viewModel.Folders.Single().Name);
        Assert.Equal(string.Empty, viewModel.NewFolderName);
        Assert.False(viewModel.IsEmpty);
    }

    [Fact]
    public async Task SaveCommand_OrdnerGewaehlt_SchiebtListeInDenOrdnerUndWiederHeraus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("Arbeit", _none);
        await fixture.Service.CreateAsync("Liste", _none);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];

        var intoFolder = Assert.IsType<ListEditorViewModel>(viewModel.Editor);
        intoFolder.Folder = intoFolder.FolderChoices.Single(choice => choice.Id == folder.Id);
        await intoFolder.SaveCommand.ExecuteAsync(null);
        var inside = viewModel.Folders.Single().Lists.Count;
        var rootInside = viewModel.Items.Count;
        var outOfFolder = Assert.IsType<ListEditorViewModel>(viewModel.Editor);
        outOfFolder.Folder = outOfFolder.FolderChoices[0];
        await outOfFolder.SaveCommand.ExecuteAsync(null);

        Assert.Equal((1, 0), (inside, rootInside));
        Assert.Empty(viewModel.Folders.Single().Lists);
        Assert.Single(viewModel.Items);
    }

    [Fact]
    public async Task MoveToAsync_ListeImOrdner_SortiertNurInnerhalbDesOrdners()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("Arbeit", _none);
        var first = await fixture.Service.CreateAsync("A", _none);
        var second = await fixture.Service.CreateAsync("B", _none);
        await fixture.Service.CreateAsync("Wurzel", _none);
        await fixture.Folders.MoveListAsync(first.Id, folder.Id, _none);
        await fixture.Folders.MoveListAsync(second.Id, folder.Id, _none);
        var viewModel = await LoadedAsync(fixture);
        var inFolder = viewModel.Folders.Single().Lists;

        await viewModel.MoveToAsync(inFolder[1], 0);

        Assert.Equal(["B", "A"], viewModel.Folders.Single().Lists.Select(list => list.Name));
        Assert.Equal("Wurzel", viewModel.Items.Single().Name);
    }

    [Fact]
    public async Task DeleteCommand_OrdnerMitListe_BehaeltDieListeAufDerOberstenEbene()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("Arbeit", _none);
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.Folders.MoveListAsync(list.Id, folder.Id, _none);
        var viewModel = await LoadedAsync(fixture);

        await viewModel.Folders.Single().DeleteCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.Folders);
        Assert.Equal("Liste", viewModel.Items.Single().Name);
    }

    [Fact]
    public async Task ToggleCommand_Ordner_KlapptZuUndBleibtNachNeuladenZu()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Folders.CreateAsync("Arbeit", _none);
        var viewModel = await LoadedAsync(fixture);

        await viewModel.Folders.Single().ToggleCommand.ExecuteAsync(null);
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(viewModel.Folders.Single().IsCollapsed);
        Assert.False(viewModel.Folders.Single().IsExpanded);
    }

    [Fact]
    public async Task CommitRenameCommand_NeuerName_BenenntOrdnerUm()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Folders.CreateAsync("Arbeit", _none);
        var viewModel = await LoadedAsync(fixture);
        var folder = viewModel.Folders.Single();

        folder.BeginRenameCommand.Execute(null);
        folder.EditName = "Job";
        await folder.CommitRenameCommand.ExecuteAsync(null);

        Assert.Equal("Job", viewModel.Folders.Single().Name);
    }
}
