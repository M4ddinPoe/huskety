using Huskety.App.Application.Lists;

namespace Huskety.App.Tests.Lists;

public sealed class FolderServiceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task CreateAsync_ZweiOrdner_SindInAnlegereihenfolgeUndAufgeklappt()
    {
        using var fixture = await ListFixture.CreateAsync();

        await fixture.Folders.CreateAsync("  Arbeit ", _none);
        await fixture.Folders.CreateAsync("Privat", _none);

        var folders = await fixture.Folders.GetFoldersAsync(_none);
        Assert.Equal(["Arbeit", "Privat"], folders.Select(folder => folder.Name));
        Assert.All(folders, folder => Assert.False(folder.IsCollapsed));
    }

    [Fact]
    public async Task CreateAsync_LeererName_WirftArgumentException()
    {
        using var fixture = await ListFixture.CreateAsync();

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.Folders.CreateAsync(" ", _none));
    }

    [Fact]
    public async Task RenameAsync_NeuerName_WirdGespeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);

        await fixture.Folders.RenameAsync(folder.Id, "B", _none);

        Assert.Equal("B", (await fixture.Folders.GetFoldersAsync(_none)).Single().Name);
    }

    [Fact]
    public async Task SetCollapsedAsync_Zugeklappt_BleibtGespeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);

        await fixture.Folders.SetCollapsedAsync(folder.Id, true, _none);

        Assert.True((await fixture.Folders.GetFoldersAsync(_none)).Single().IsCollapsed);
    }

    [Fact]
    public async Task MoveListAsync_InOrdnerUndWiederHeraus_AendertNurDieZuordnung()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);
        var list = await fixture.Service.CreateAsync("Liste", _none);

        await fixture.Folders.MoveListAsync(list.Id, folder.Id, _none);
        var inside = (await fixture.Service.GetListsAsync(_none)).Single().FolderId;
        await fixture.Folders.MoveListAsync(list.Id, null, _none);
        var outside = (await fixture.Service.GetListsAsync(_none)).Single().FolderId;

        Assert.Equal(folder.Id, inside);
        Assert.Null(outside);
    }

    [Fact]
    public async Task MoveListAsync_UnbekannterOrdner_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.Folders.MoveListAsync(list.Id, Guid.NewGuid(), _none));
    }

    [Fact]
    public async Task DeleteAsync_OrdnerMitListen_BehaeltListenUndAufgaben()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.AddTaskAsync(list.Id);
        await fixture.Folders.MoveListAsync(list.Id, folder.Id, _none);

        await fixture.Folders.DeleteAsync(folder.Id, _none);

        var remaining = (await fixture.Service.GetListsAsync(_none)).Single();
        Assert.Equal((list.Id, null, 1), (remaining.Id, remaining.FolderId, remaining.TaskCount));
        Assert.Empty(await fixture.Folders.GetFoldersAsync(_none));
    }

    [Fact]
    public async Task DeleteAsync_BereitsGeloeschteListeImOrdner_LoestOrdnerReferenz()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.Folders.MoveListAsync(list.Id, folder.Id, _none);
        await fixture.Service.DeleteAsync(list.Id, _none);

        await fixture.Folders.DeleteAsync(folder.Id, _none);

        var stored = await fixture.Lists.FindAsync(list.Id, _none);
        Assert.Null(stored!.FolderId.Value);
    }

    [Fact]
    public async Task DeleteAsync_Ordner_BleibtAlsSoftDeleteErhalten()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);

        await fixture.Folders.DeleteAsync(folder.Id, _none);

        var stored = await fixture.FolderRepository.FindAsync(folder.Id, _none);
        Assert.True(stored!.Deleted.Value);
    }

    [Fact]
    public async Task MoveAsync_ListenImOrdner_SortiertNurInnerhalbDerGruppe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);
        var first = await fixture.Service.CreateAsync("A1", _none);
        await fixture.Service.CreateAsync("Root", _none);
        var second = await fixture.Service.CreateAsync("A2", _none);
        await fixture.Folders.MoveListAsync(first.Id, folder.Id, _none);
        await fixture.Folders.MoveListAsync(second.Id, folder.Id, _none);

        await fixture.Service.MoveAsync(second.Id, 0, _none);

        var inFolder = (await fixture.Service.GetListsAsync(_none)).Where(list => list.FolderId == folder.Id);
        Assert.Equal(["A2", "A1"], inFolder.Select(list => list.Name));
    }

    [Fact]
    public async Task MoveListAsync_NachMoveAsyncInAndereGruppe_HatEindeutigeSortierwerteAmEnde()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("A", _none);
        var first = await fixture.Service.CreateAsync("A1", _none);
        var second = await fixture.Service.CreateAsync("A2", _none);
        var root = await fixture.Service.CreateAsync("Root", _none);
        await fixture.Folders.MoveListAsync(first.Id, folder.Id, _none);
        await fixture.Folders.MoveListAsync(second.Id, folder.Id, _none);
        await fixture.Service.MoveAsync(second.Id, 0, _none);

        await fixture.Folders.MoveListAsync(root.Id, folder.Id, _none);

        var stored = await Task.WhenAll(new[] { first, second, root }.Select(list => fixture.Lists.FindAsync(list.Id, _none)));
        Assert.Equal(3, stored.Select(list => list!.SortOrder.Value).Distinct().Count());
        var inFolder = (await fixture.Service.GetListsAsync(_none)).Where(list => list.FolderId == folder.Id);
        Assert.Equal(["A2", "A1", "Root"], inFolder.Select(list => list.Name));
    }
}
