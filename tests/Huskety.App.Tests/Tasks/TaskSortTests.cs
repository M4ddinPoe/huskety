using Huskety.App.Tests.Lists;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Tasks;

public sealed class TaskSortTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task ReorderAsync_AufgabeNachVorn_AendertDieEigeneReihenfolge()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "A", _none);
        await fixture.TaskService.AddAsync(list.Id, "B", _none);
        var third = await fixture.TaskService.AddAsync(list.Id, "C", _none);

        await fixture.TaskService.ReorderAsync(third.Id, 0, _none);

        Assert.Equal(["C", "A", "B"], (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Select(task => task.Title));
    }

    [Fact]
    public async Task ReorderAsync_IndexAusserhalb_SetztAnsEnde()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var first = await fixture.TaskService.AddAsync(list.Id, "A", _none);
        await fixture.TaskService.AddAsync(list.Id, "B", _none);

        await fixture.TaskService.ReorderAsync(first.Id, 99, _none);

        Assert.Equal(["B", "A"], (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Select(task => task.Title));
    }

    [Fact]
    public async Task GetTasksAsync_NachDatum_OrdnetTagUhrzeitUndOhneDatumZuletzt()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Ohne", _none);
        var late = await fixture.TaskService.AddAsync(list.Id, "Spaet", _none);
        var timed = await fixture.TaskService.AddAsync(list.Id, "Mit Uhrzeit", _none);
        var allDay = await fixture.TaskService.AddAsync(list.Id, "Ganztags", _none);
        await fixture.TaskService.AddAsync(list.Id, "Ohne 2", _none);
        await fixture.TaskService.SetDueAsync(late.Id, new DateOnly(2027, 1, 5), null, _none);
        await fixture.TaskService.SetDueAsync(timed.Id, new DateOnly(2027, 1, 2), new TimeOnly(9, 0), _none);
        await fixture.TaskService.SetDueAsync(allDay.Id, new DateOnly(2027, 1, 2), null, _none);

        await fixture.TaskService.SetSortByDateAsync(list.Id, true, _none);

        var titles = (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Select(task => task.Title);
        Assert.Equal(["Ganztags", "Mit Uhrzeit", "Spaet", "Ohne", "Ohne 2"], titles);
    }

    [Fact]
    public async Task GetTasksAsync_NachDatumMitErledigten_SortiertErledigteWieOffene()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var done = await fixture.TaskService.AddAsync(list.Id, "Erledigt", _none);
        var open = await fixture.TaskService.AddAsync(list.Id, "Offen", _none);
        await fixture.TaskService.SetDueAsync(done.Id, new DateOnly(2027, 1, 9), null, _none);
        await fixture.TaskService.SetDueAsync(open.Id, new DateOnly(2027, 1, 3), null, _none);
        await fixture.TaskService.SetCompletedAsync(done.Id, true, _none);

        await fixture.TaskService.SetSortByDateAsync(list.Id, true, _none);

        Assert.Equal(["Offen", "Erledigt"], (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Select(task => task.Title));
    }

    [Fact]
    public async Task SetSortByDateAsync_ZurueckGeschaltet_EigeneReihenfolgeUnveraendert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var first = await fixture.TaskService.AddAsync(list.Id, "A", _none);
        var second = await fixture.TaskService.AddAsync(list.Id, "B", _none);
        await fixture.TaskService.AddAsync(list.Id, "C", _none);
        await fixture.TaskService.ReorderAsync(second.Id, 0, _none);
        await fixture.TaskService.SetDueAsync(first.Id, new DateOnly(2027, 1, 1), null, _none);
        var before = await fixture.Tasks.ListActiveByListAsync(list.Id, _none);

        await fixture.TaskService.SetSortByDateAsync(list.Id, true, _none);
        await fixture.TaskService.SetSortByDateAsync(list.Id, false, _none);

        var after = await fixture.Tasks.ListActiveByListAsync(list.Id, _none);
        Assert.Equal(before.OrderBy(task => task.Id).Select(task => task.SortOrder), after.OrderBy(task => task.Id).Select(task => task.SortOrder));
        Assert.Equal(["B", "A", "C"], (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Select(task => task.Title));
    }

    [Fact]
    public async Task SetSortByDateAsync_NurDieseListe_AndereBleibtManuell()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var other = await fixture.Service.CreateAsync("Andere", _none);

        await fixture.TaskService.SetSortByDateAsync(list.Id, true, _none);

        Assert.True(await fixture.TaskService.GetSortByDateAsync(list.Id, _none));
        Assert.False(await fixture.TaskService.GetSortByDateAsync(other.Id, _none));
    }

    [Fact]
    public async Task SetSortByDateAsync_Eingang_LaesstSichUmschalten()
    {
        using var fixture = await ListFixture.CreateAsync();
        var inbox = (await fixture.Service.GetListsAsync(_none))[0];

        await fixture.TaskService.SetSortByDateAsync(inbox.Id, true, _none);

        Assert.True(await fixture.TaskService.GetSortByDateAsync(inbox.Id, _none));
    }

    [Fact]
    public async Task SetSortByDateAsync_Umschalten_StempeltNurDasSortierfeld()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var before = await fixture.Lists.FindAsync(list.Id, _none);
        fixture.Clock.Advance(TimeSpan.FromMinutes(5));

        await fixture.TaskService.SetSortByDateAsync(list.Id, true, _none);

        var after = await fixture.Lists.FindAsync(list.Id, _none);
        Assert.Equal(TaskSort.ByDate, after!.Sort.Value);
        Assert.True(after.Sort.UpdatedAt > before!.Sort.UpdatedAt);
        Assert.Equal(before.Title, after.Title);
        Assert.Equal(before.SortOrder, after.SortOrder);
    }

    [Fact]
    public async Task SetSortByDateAsync_GeloeschteListe_WirftKeyNotFound()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.Service.DeleteAsync(list.Id, _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.SetSortByDateAsync(list.Id, true, _none));
    }
}
