using Huskety.App.Application.Reminders;
using Huskety.App.Tests.Lists;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Trash;

public sealed class TrashPurgeContentTests
{
    private static readonly CancellationToken _ct = CancellationToken.None;

    private static async Task<TodoTask> AddTaskWithContentAsync(ListFixture fixture, Guid listId, string title)
    {
        var task = await fixture.TaskService.AddAsync(listId, title, _ct);
        var step = TaskStep.Create(task.Id, "Geheimer Schritt", 0, fixture.Clock);
        await fixture.Steps.SaveAsync(step, _ct);
        await fixture.ReminderService.SetAsync(task.Id, ReminderDto.At(new DateOnly(2030, 1, 1), new TimeOnly(8, 0)), _ct);
        return (await fixture.Tasks.FindAsync(task.Id, _ct))!;
    }

    [Fact]
    public async Task DeleteTaskPermanentlyAsync_AufgabeMitSchrittenUndErinnerung_LoeschtSchritteUndErinnerung()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await AddTaskWithContentAsync(fixture, list.Id, "Milch");
        await fixture.TaskService.DeleteAsync(task.Id, _ct);

        await fixture.Trash.DeleteTaskPermanentlyAsync(task.Id, _ct);

        var step = Assert.Single(await fixture.Steps.ListByTaskAsync(task.Id, _ct));
        Assert.Equal(string.Empty, step.Title.Value);
        Assert.True(step.Deleted.Value);
        Assert.All(await fixture.Reminders.ListByTaskAsync(task.Id, _ct), reminder => Assert.True(reminder.Deleted.Value));
        Assert.Null(await fixture.ReminderService.GetAsync(task.Id, _ct));
    }

    [Fact]
    public async Task PurgeExpiredAsync_ListeMitAktiverAufgabe_LoeschtSchritteUndErinnerungen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await AddTaskWithContentAsync(fixture, list.Id, "Milch");
        await fixture.Service.DeleteAsync(list.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromDays(30));

        await fixture.Trash.PurgeExpiredAsync(_ct);

        Assert.Equal(string.Empty, Assert.Single(await fixture.Steps.ListByTaskAsync(task.Id, _ct)).Title.Value);
        Assert.All(await fixture.Reminders.ListByTaskAsync(task.Id, _ct), reminder => Assert.True(reminder.Deleted.Value));
    }

    [Fact]
    public async Task EmptyAsync_ListeUndEinzelnGeloeschteAufgabeImPapierkorb_LoeschtBeidesEndgueltig()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var single = await AddTaskWithContentAsync(fixture, list.Id, "Einzeln");
        var other = await fixture.TaskService.AddAsync(list.Id, "Mit Liste", _ct);
        await fixture.TaskService.DeleteAsync(single.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Service.DeleteAsync(list.Id, _ct);

        await fixture.Trash.EmptyAsync(_ct);

        Assert.True((await fixture.Lists.FindAsync(list.Id, _ct))!.IsPurged);
        Assert.True((await fixture.Tasks.FindAsync(single.Id, _ct))!.IsPurged);
        Assert.True((await fixture.Tasks.FindAsync(other.Id, _ct))!.IsPurged);
        Assert.Equal(string.Empty, Assert.Single(await fixture.Steps.ListByTaskAsync(single.Id, _ct)).Title.Value);
        var trash = await fixture.Trash.GetTrashAsync(_ct);
        Assert.Empty(trash.Lists);
        Assert.Empty(trash.Tasks);
    }
}
