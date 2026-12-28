using Huskety.App.Tests.Lists;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Trash;

/// <summary>Bestand aus der alten Kaskade: Aufgaben, die einzeln mit dem Eingang geloescht wurden, bleiben einzeln im Papierkorb.</summary>
public sealed class TrashCascadeTests
{
    private static readonly CancellationToken _ct = CancellationToken.None;

    /// <summary>Legt zwei Eingangsaufgaben an und loescht den Eingang samt beiden einzeln, wie es die alte Kaskade tat.</summary>
    private static async Task<(Guid InboxId, TodoTask First, TodoTask Second)> DeleteInboxWithTasksAsync(ListFixture fixture)
    {
        var inboxId = TodoList.InboxIdFor(LocalUser.Id);
        await fixture.Service.GetListsAsync(_ct);
        var first = await fixture.TaskService.AddAsync(inboxId, "Eins", _ct);
        var second = await fixture.TaskService.AddAsync(inboxId, "Zwei", _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        var now = fixture.Clock.GetUtcNow();
        var inbox = (await fixture.Lists.FindAsync(inboxId, _ct))!;
        var tasks = new List<TodoTask>
        {
            (await fixture.Tasks.FindAsync(first.Id, _ct))!.MarkDeleted(now),
            (await fixture.Tasks.FindAsync(second.Id, _ct))!.MarkDeleted(now),
        };
        await fixture.Lists.SaveWithTasksAsync(inbox.MarkDeleted(now), tasks, _ct);
        return (inboxId, tasks[0], tasks[1]);
    }

    [Fact]
    public async Task PurgeExpiredAsync_AbgelaufeneListeMitAktiverAufgabe_LoeschtNurDieListe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.NoteService.SaveAsync(task.Id, "Vertraulich", _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromDays(30) + TimeSpan.FromSeconds(1));

        var purged = await fixture.Trash.PurgeExpiredAsync(_ct);

        Assert.Equal(1, purged);
        Assert.True((await fixture.Lists.FindAsync(list.Id, _ct))!.IsPurged);
        var kept = (await fixture.Tasks.FindAsync(task.Id, _ct))!;
        Assert.False(kept.IsPurged);
        Assert.False(kept.Deleted.Value);
        Assert.Equal("Vertraulich", kept.Note.Value);
        var trash = await fixture.Trash.GetTrashAsync(_ct);
        Assert.Empty(trash.Lists);
        Assert.Empty(trash.Tasks);
    }

    [Fact]
    public async Task GetListsAsync_EingangGeloeschtUndAufgabeEndgueltigGeloescht_BelebtNichtsEinzelnGeloeschtes()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (_, first, second) = await DeleteInboxWithTasksAsync(fixture);
        await fixture.Trash.DeleteTaskPermanentlyAsync(first.Id, _ct);

        await fixture.Service.GetListsAsync(_ct);

        Assert.True((await fixture.Tasks.FindAsync(first.Id, _ct))!.IsPurged);
        Assert.True((await fixture.Tasks.FindAsync(second.Id, _ct))!.Deleted.Value);
    }

    [Fact]
    public async Task RestoreTaskAsync_EingangGeloescht_HoltDenEingangUndNurDieseAufgabeZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (inboxId, first, second) = await DeleteInboxWithTasksAsync(fixture);

        await fixture.Trash.RestoreTaskAsync(first.Id, _ct);

        Assert.False((await fixture.Lists.FindAsync(inboxId, _ct))!.Deleted.Value);
        Assert.False((await fixture.Tasks.FindAsync(first.Id, _ct))!.Deleted.Value);
        Assert.True((await fixture.Tasks.FindAsync(second.Id, _ct))!.Deleted.Value);
    }

    [Fact]
    public async Task RestoreTaskAsync_EingangGeloeschtUndAndereAufgabeEndgueltigGeloescht_BelebtDieLeicheNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (_, first, second) = await DeleteInboxWithTasksAsync(fixture);
        await fixture.Trash.DeleteTaskPermanentlyAsync(second.Id, _ct);

        await fixture.Trash.RestoreTaskAsync(first.Id, _ct);

        Assert.False((await fixture.Tasks.FindAsync(first.Id, _ct))!.Deleted.Value);
        Assert.True((await fixture.Tasks.FindAsync(second.Id, _ct))!.IsPurged);
    }
}
