using Huskety.App.Application.Lists;
using Huskety.App.Tests.Lists;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Trash;

public sealed class TrashServiceTests
{
    private static readonly CancellationToken _ct = CancellationToken.None;

    [Fact]
    public async Task GetTrashAsync_AufgabeGeloescht_ListetSieMitHerkunftsliste()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);

        var trash = await fixture.Trash.GetTrashAsync(_ct);

        var entry = Assert.Single(trash.Tasks);
        Assert.Equal("Milch", entry.Title);
        Assert.Equal("Einkauf", entry.ListName);
        Assert.False(entry.ListIsInbox);
        Assert.Empty(trash.Lists);
    }

    [Fact]
    public async Task GetTrashAsync_ListeGeloescht_ZeigtNurDieListeMitAufgabenzahl()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);

        var trash = await fixture.Trash.GetTrashAsync(_ct);

        var entry = Assert.Single(trash.Lists);
        Assert.Equal(1, entry.TaskCount);
        Assert.Empty(trash.Tasks);
    }

    [Fact]
    public async Task RestoreTaskAsync_ListeVorhanden_KehrtInAlteListeZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);

        await fixture.Trash.RestoreTaskAsync(task.Id, _ct);

        var restored = await fixture.Tasks.FindAsync(task.Id, _ct);
        Assert.Equal(list.Id, restored!.ListId.Value);
        Assert.False(restored.Deleted.Value);
        Assert.Empty((await fixture.Trash.GetTrashAsync(_ct)).Tasks);
    }

    [Fact]
    public async Task RestoreTaskAsync_ListeEndgueltigGeloescht_LandetImEingang()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Service.DeleteAsync(list.Id, _ct);
        await fixture.Trash.DeleteListPermanentlyAsync(list.Id, _ct);

        await fixture.Trash.RestoreTaskAsync(task.Id, _ct);

        var restored = await fixture.Tasks.FindAsync(task.Id, _ct);
        Assert.Equal(TodoList.InboxIdFor(LocalUser.Id), restored!.ListId.Value);
        Assert.False(restored.Deleted.Value);
    }

    [Fact]
    public async Task RestoreTaskAsync_ListeImPapierkorb_HoltDieListeMitZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Service.DeleteAsync(list.Id, _ct);

        await fixture.Trash.RestoreTaskAsync(task.Id, _ct);

        Assert.Contains(await fixture.Service.GetListsAsync(_ct), item => item.Id == list.Id);
        Assert.False((await fixture.Tasks.FindAsync(task.Id, _ct))!.Deleted.Value);
    }

    [Fact]
    public async Task RestoreListAsync_ListeMitAufgaben_StelltNurMitgeloeschteAufgabenWiederHer()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var early = await fixture.TaskService.AddAsync(list.Id, "Frueher", _ct);
        var with = await fixture.TaskService.AddAsync(list.Id, "Mit Liste", _ct);
        await fixture.TaskService.DeleteAsync(early.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Service.DeleteAsync(list.Id, _ct);

        await fixture.Trash.RestoreListAsync(list.Id, _ct);

        Assert.False((await fixture.Tasks.FindAsync(with.Id, _ct))!.Deleted.Value);
        Assert.True((await fixture.Tasks.FindAsync(early.Id, _ct))!.Deleted.Value);
        Assert.Equal(early.Id, Assert.Single((await fixture.Trash.GetTrashAsync(_ct)).Tasks).Id);
    }

    [Fact]
    public async Task RestoreListAsync_OrdnerGeloescht_KehrtAufObersteEbeneZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("Arbeit", _ct);
        var list = await fixture.Service.CreateAsync("Projekt", _ct);
        await fixture.Folders.MoveListAsync(list.Id, folder.Id, _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);
        var stored = await fixture.FolderRepository.FindAsync(folder.Id, _ct);
        await fixture.FolderRepository.SaveAsync(stored!.MarkDeleted(fixture.Clock.GetUtcNow()), _ct);

        await fixture.Trash.RestoreListAsync(list.Id, _ct);

        Assert.Null((await fixture.Lists.FindAsync(list.Id, _ct))!.FolderId.Value);
    }

    [Fact]
    public async Task RestoreListAsync_OrdnerVorhanden_KehrtInDenOrdnerZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var folder = await fixture.Folders.CreateAsync("Arbeit", _ct);
        var list = await fixture.Service.CreateAsync("Projekt", _ct);
        await fixture.Folders.MoveListAsync(list.Id, folder.Id, _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);

        await fixture.Trash.RestoreListAsync(list.Id, _ct);

        Assert.Equal(folder.Id, (await fixture.Lists.FindAsync(list.Id, _ct))!.FolderId.Value);
    }

    [Fact]
    public async Task DeleteTaskPermanentlyAsync_AufgabeMitNotiz_LeertTitelUndNotiz()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Geheim", _ct);
        await fixture.NoteService.SaveAsync(task.Id, "Vertraulich", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);

        await fixture.Trash.DeleteTaskPermanentlyAsync(task.Id, _ct);

        var stored = await fixture.Tasks.FindAsync(task.Id, _ct);
        Assert.True(stored!.IsPurged);
        var note = Assert.Single(await fixture.Notes.ListByTaskAsync(task.Id, _ct));
        Assert.Equal(string.Empty, note.Text.Value);
        Assert.True(note.Deleted.Value);
        Assert.Empty((await fixture.Trash.GetTrashAsync(_ct)).Tasks);
    }

    [Fact]
    public async Task EmptyAsync_AufgabenUndListen_LeertDenPapierkorb()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var other = await fixture.Service.CreateAsync("Andere", _ct);
        var task = await fixture.TaskService.AddAsync(other.Id, "Einzeln", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);

        await fixture.Trash.EmptyAsync(_ct);

        var trash = await fixture.Trash.GetTrashAsync(_ct);
        Assert.Empty(trash.Tasks);
        Assert.Empty(trash.Lists);
        Assert.True((await fixture.Lists.FindAsync(list.Id, _ct))!.IsPurged);
    }

    [Fact]
    public async Task GetTrashAsync_MehrereGeloescht_NeuesteLoeschungZuerst()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var first = await fixture.TaskService.AddAsync(list.Id, "Alt", _ct);
        var second = await fixture.TaskService.AddAsync(list.Id, "Neu", _ct);
        await fixture.TaskService.DeleteAsync(first.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        await fixture.TaskService.DeleteAsync(second.Id, _ct);

        var trash = await fixture.Trash.GetTrashAsync(_ct);

        Assert.Equal(["Neu", "Alt"], trash.Tasks.Select(task => task.Title));
    }

    [Fact]
    public async Task DeleteListPermanentlyAsync_AktiveAufgabeInListe_WirdMitgeloescht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));
        var synced = TodoTask.Create(list.Id, "Per Sync", 1000, fixture.Clock);
        await fixture.Tasks.SaveAsync(synced, _ct);

        await fixture.Trash.DeleteListPermanentlyAsync(list.Id, _ct);

        Assert.True((await fixture.Tasks.FindAsync(synced.Id, _ct))!.IsPurged);
        Assert.Empty((await fixture.Trash.GetTrashAsync(_ct)).Tasks);
    }

    [Fact]
    public async Task PurgeExpiredAsync_Nach30Tagen_LoeschtEndgueltig()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromDays(30));

        var purged = await fixture.Trash.PurgeExpiredAsync(_ct);

        Assert.Equal(1, purged);
        Assert.True((await fixture.Tasks.FindAsync(task.Id, _ct))!.IsPurged);
    }

    [Fact]
    public async Task PurgeExpiredAsync_VorAblauf_BehaeltAlles()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromDays(29));

        var purged = await fixture.Trash.PurgeExpiredAsync(_ct);

        Assert.Equal(0, purged);
        Assert.Single((await fixture.Trash.GetTrashAsync(_ct)).Lists);
    }
}
