using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Lists;

/// <summary>Zwei simulierte Geraete (je eigene Datenbank) fuer Eingang und Verschieben.</summary>
public sealed class InboxTwoDeviceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task GetListsAsync_EingangAufZweiGeraetenAngelegt_HatGleicheKennungUndBleibtEinzigerEingang()
    {
        using var deviceA = await ListFixture.CreateAsync();
        using var deviceB = await ListFixture.CreateAsync();

        var inboxA = (await deviceA.Service.GetListsAsync(_none))[0];
        var inboxB = (await deviceB.Service.GetListsAsync(_none))[0];
        await deviceB.Lists.SaveAsync((await deviceA.Lists.FindAsync(inboxA.Id, _none))!, _none);

        Assert.Equal(inboxA.Id, inboxB.Id);
        Assert.Single(await deviceB.Lists.ListAsync(_none), list => list.IsInbox);
        Assert.Single(await deviceB.Service.GetListsAsync(_none), list => list.IsInbox);
    }

    [Fact]
    public async Task GetListsAsync_EingangAufGeraetAGeloescht_GeraetBEmpfaengtLoeschungUndReaktiviertMitAufgaben()
    {
        using var deviceA = await ListFixture.CreateAsync();
        using var deviceB = await ListFixture.CreateAsync();
        var inboxId = (await deviceA.Service.GetListsAsync(_none))[0].Id;
        var task = await deviceA.TaskService.AddAsync(inboxId, "Milch", _none);
        await CopyInboxAsync(deviceA, deviceB, inboxId, task.Id);
        deviceA.Clock.Advance(TimeSpan.FromMinutes(1));
        await DeleteInboxCascadingAsync(deviceA, inboxId, task.Id);
        await CopyInboxAsync(deviceA, deviceB, inboxId, task.Id);
        deviceB.Clock.Advance(TimeSpan.FromMinutes(5));

        var lists = await deviceB.Service.GetListsAsync(_none);

        Assert.True(lists[0].IsInbox);
        Assert.Equal(inboxId, lists[0].Id);
        Assert.Equal(["Milch"], (await deviceB.TaskService.GetTasksAsync(inboxId, _none)).Select(t => t.Title));
        Assert.Single(await deviceB.Lists.ListAsync(_none), list => list.IsInbox);
    }

    [Fact]
    public async Task GetListsAsync_EingangMitKaskadeGeloescht_StelltNurMitgeloeschteAufgabenWiederHer()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inboxId = (await fixture.Service.GetListsAsync(_none))[0].Id;
        var early = await fixture.TaskService.AddAsync(inboxId, "Frueh geloescht", _none);
        var cascaded = await fixture.TaskService.AddAsync(inboxId, "Mitgeloescht", _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.TaskService.DeleteAsync(early.Id, _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await DeleteInboxCascadingAsync(fixture, inboxId, cascaded.Id);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        await fixture.Service.GetListsAsync(_none);

        Assert.Equal(["Mitgeloescht"], (await fixture.TaskService.GetTasksAsync(inboxId, _none)).Select(t => t.Title));
    }

    [Fact]
    public async Task MoveAsync_GleichzeitigAufZweiGeraeten_BehaeltSpaeterenListenwechselUndAndereFelder()
    {
        using var deviceA = await ListFixture.CreateAsync();
        using var deviceB = await ListFixture.CreateAsync();
        var inboxId = (await deviceA.Service.GetListsAsync(_none))[0].Id;
        var first = await deviceA.Service.CreateAsync("Ziel A", _none);
        var second = await deviceA.Service.CreateAsync("Ziel B", _none);
        var task = await deviceA.TaskService.AddAsync(inboxId, "Milch", _none);
        foreach (var id in new[] { inboxId, first.Id, second.Id })
        {
            await deviceB.Lists.SaveAsync((await deviceA.Lists.FindAsync(id, _none))!, _none);
        }

        await deviceB.Tasks.SaveAsync((await deviceA.Tasks.FindAsync(task.Id, _none))!, _none);
        deviceA.Clock.Advance(TimeSpan.FromMinutes(1));
        deviceB.Clock.Advance(TimeSpan.FromMinutes(2));

        await deviceA.TaskService.MoveAsync(task.Id, first.Id, _none);
        await deviceB.TaskService.MoveAsync(task.Id, second.Id, _none);

        var movedA = (await deviceA.Tasks.FindAsync(task.Id, _none))!;
        var movedB = (await deviceB.Tasks.FindAsync(task.Id, _none))!;
        Assert.True(movedB.ListId.UpdatedAt > movedA.ListId.UpdatedAt);
        Assert.Equal((first.Id, second.Id), (movedA.ListId.Value, movedB.ListId.Value));
        Assert.Equal(movedA.Title, movedB.Title);
        Assert.Equal(movedA.Completed, movedB.Completed);
    }

    private static async Task CopyInboxAsync(ListFixture from, ListFixture to, Guid inboxId, Guid taskId)
    {
        await to.Lists.SaveAsync((await from.Lists.FindAsync(inboxId, _none))!, _none);
        await to.Tasks.SaveAsync((await from.Tasks.FindAsync(taskId, _none))!, _none);
    }

    /// <summary>Simuliert einen aelteren Stand: Eingang samt Aufgaben mit gleichem Zeitpunkt soft-geloescht.</summary>
    private static async Task DeleteInboxCascadingAsync(ListFixture fixture, Guid inboxId, Guid taskId)
    {
        var now = fixture.Clock.GetUtcNow();
        var inbox = (await fixture.Lists.FindAsync(inboxId, _none))!;
        var task = (await fixture.Tasks.FindAsync(taskId, _none))!;
        await fixture.Lists.SaveWithTasksAsync(inbox.MarkDeleted(now), [task.MarkDeleted(now)], _none);
    }
}
