using Huskety.App.Application.Lists;
using Huskety.App.ViewModels.Lists;
using Lucide.Avalonia;

namespace Huskety.App.Tests.Lists;

public sealed class ListsViewModelTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<ListsViewModel> LoadedAsync(ListFixture fixture)
    {
        var viewModel = new ListsViewModel(fixture.Service, fixture.Folders);
        await viewModel.LoadCommand.ExecuteAsync(null);
        return viewModel;
    }

    [Fact]
    public async Task AddCommand_NameEingegeben_LegtListeAnUndWaehltSieAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = await LoadedAsync(fixture);
        viewModel.NewName = "Einkauf";

        await viewModel.AddCommand.ExecuteAsync(null);

        Assert.Equal("Einkauf", viewModel.Selected?.Name);
        Assert.Equal(string.Empty, viewModel.NewName);
        Assert.False(viewModel.IsEmpty);
        Assert.NotNull(viewModel.Editor);
    }

    [Fact]
    public async Task IsEmpty_NurEingangVorhanden_IstFalse()
    {
        using var fixture = await ListFixture.CreateAsync();

        var viewModel = await LoadedAsync(fixture);

        Assert.NotNull(viewModel.Inbox);
        Assert.Empty(viewModel.Items);
        Assert.False(viewModel.IsEmpty);
    }

    [Fact]
    public async Task AddCommand_LeererName_KannNichtAusgefuehrtWerden()
    {
        using var fixture = await ListFixture.CreateAsync();
        var viewModel = await LoadedAsync(fixture);

        Assert.False(viewModel.AddCommand.CanExecute(null));
    }

    [Fact]
    public async Task MoveDownCommand_ErsteListe_TauschtMitZweiter()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("A", _none);
        await fixture.Service.CreateAsync("B", _none);
        var viewModel = await LoadedAsync(fixture);

        await viewModel.MoveDownCommand.ExecuteAsync(viewModel.Items[0]);

        Assert.Equal(["B", "A"], viewModel.Items.Select(item => item.Name));
    }

    [Fact]
    public async Task MoveToAsync_LetzteListeAnDenAnfang_SortiertUm()
    {
        using var fixture = await ListFixture.CreateAsync();
        foreach (var name in new[] { "A", "B", "C" })
        {
            await fixture.Service.CreateAsync(name, _none);
        }

        var viewModel = await LoadedAsync(fixture);

        await viewModel.MoveToAsync(viewModel.Items[2], 0);

        Assert.Equal(["C", "A", "B"], viewModel.Items.Select(item => item.Name));
    }

    [Fact]
    public async Task MoveToAsync_AndereListeGewaehlt_BehaeltDieAuswahl()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("A", _none);
        await fixture.Service.CreateAsync("B", _none);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];

        await viewModel.MoveToAsync(viewModel.Items[1], 0);

        Assert.Equal(["B", "A"], viewModel.Items.Select(item => item.Name));
        Assert.Equal("A", viewModel.Selected?.Name);
        Assert.True(viewModel.Items[1].IsSelected);
    }

    [Fact]
    public async Task DeleteCommand_ListeMitAufgaben_FragtNachUndLoeschtNochNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);
        await fixture.AddTaskAsync(created.Id);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];

        var editor = viewModel.Editor ?? throw new InvalidOperationException();
        await editor.DeleteCommand.ExecuteAsync(null);

        Assert.True(editor.IsConfirmingDelete);
        Assert.Single(await fixture.UserListsAsync());
    }

    [Fact]
    public async Task ConfirmDeleteCommand_ListeMitAufgaben_LoeschtDieListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);
        await fixture.AddTaskAsync(created.Id);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];

        await viewModel.Editor!.ConfirmDeleteCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.Items);
        Assert.Null(viewModel.Editor);
    }

    [Fact]
    public async Task CancelDeleteCommand_NachAbfrage_BehaeltDieListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("A", _none);
        await fixture.AddTaskAsync(created.Id);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];
        var editor = viewModel.Editor ?? throw new InvalidOperationException();
        await editor.DeleteCommand.ExecuteAsync(null);

        editor.CancelDeleteCommand.Execute(null);

        Assert.False(editor.IsConfirmingDelete);
        Assert.Single(viewModel.Items);
    }

    [Fact]
    public async Task DeleteCommand_LeereListe_LoeschtSofortOhneNachfrage()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("A", _none);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];

        await viewModel.Editor!.DeleteCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.Items);
    }

    [Fact]
    public async Task SaveCommand_FarbeSymbolUndNameGeaendert_WirdUebernommen()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("A", _none);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];
        var editor = viewModel.Editor!;

        editor.Name = "Haus";
        editor.SelectColorCommand.Execute("#3B7DD8");
        editor.SelectIconCommand.Execute("House");
        await editor.SaveCommand.ExecuteAsync(null);

        var saved = viewModel.Items.Single();
        Assert.Equal(("Haus", "#3B7DD8", "House"), (saved.Name, saved.Color, saved.Icon));
    }

    [Fact]
    public async Task SaveCommand_UngueltigeFarbe_KannNichtAusgefuehrtWerden()
    {
        using var fixture = await ListFixture.CreateAsync();
        await fixture.Service.CreateAsync("A", _none);
        var viewModel = await LoadedAsync(fixture);
        viewModel.Selected = viewModel.Items[0];

        var editor = viewModel.Editor ?? throw new InvalidOperationException();
        editor.Color = "blau";

        Assert.False(editor.SaveCommand.CanExecute(null));
    }

    [Fact]
    public void Icons_AlleSymbolnamenDerAuswahl_GibtEsInLucide()
    {
        foreach (var name in ListPalette.Icons)
        {
            Assert.True(Enum.TryParse<LucideIconKind>(name, out _), name);
        }
    }
}
