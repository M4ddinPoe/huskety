using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Tasks;

public sealed class DueServiceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<(ListFixture Fixture, Guid TaskId, Guid ListId)> CreateAsync()
    {
        var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Aufgabe", _none);
        return (fixture, task.Id, list.Id);
    }

    [Fact]
    public async Task SetDueAsync_TagOhneUhrzeit_WirdGespeichertUndGeladen()
    {
        var (fixture, id, listId) = await CreateAsync();
        using var _ = fixture;

        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), null, _none);
        var task = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        Assert.Equal(new DateOnly(2026, 3, 14), task.DueDate);
        Assert.Null(task.DueTime);
    }

    [Fact]
    public async Task SetDueAsync_UhrzeitOhneTag_WirdAbgewiesen()
    {
        var (fixture, id, _) = await CreateAsync();
        using var _ = fixture;

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.TaskService.SetDueAsync(id, null, new TimeOnly(9, 0), _none));
    }

    [Fact]
    public async Task SetDueAsync_TagEntfernt_LoeschtAuchDieUhrzeit()
    {
        var (fixture, id, listId) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 14), new TimeOnly(9, 0), _none);

        await fixture.TaskService.SetDueAsync(id, null, null, _none);
        var task = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        Assert.Null(task.DueDate);
        Assert.Null(task.DueTime);
    }

    [Fact]
    public async Task GetTasksAsync_TagOhneUhrzeit_IstErstAmFolgetagUeberfaellig()
    {
        var (fixture, id, listId) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 1), null, _none);
        var heute = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        fixture.Clock.Advance(TimeSpan.FromDays(1));
        var morgen = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        Assert.False(heute.IsOverdue);
        Assert.True(morgen.IsOverdue);
    }

    [Fact]
    public async Task GetTasksAsync_TagMitUhrzeit_IstAbDerUhrzeitUeberfaellig()
    {
        var (fixture, id, listId) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 1), new TimeOnly(9, 0), _none);
        var vorher = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        fixture.Clock.Advance(TimeSpan.FromMinutes(31));
        var nachher = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        Assert.False(vorher.IsOverdue);
        Assert.True(nachher.IsOverdue);
    }

    [Fact]
    public async Task GetTasksAsync_AndereZeitzone_NeunUhrBleibtNeunUhr()
    {
        var (fixture, id, listId) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 3, 1), new TimeOnly(9, 0), _none);

        fixture.Clock.Zone = TimeZoneInfo.CreateCustomTimeZone("Plus5", TimeSpan.FromHours(5), "Plus5", "Plus5");
        var task = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        Assert.Equal(new TimeOnly(9, 0), task.DueTime);
        Assert.True(task.IsOverdue);
    }

    [Fact]
    public async Task GetTasksAsync_ErledigteAufgabe_IstNichtUeberfaellig()
    {
        var (fixture, id, listId) = await CreateAsync();
        using var _ = fixture;
        await fixture.TaskService.SetDueAsync(id, new DateOnly(2026, 2, 1), null, _none);
        await fixture.TaskService.SetCompletedAsync(id, true, _none);

        var task = Assert.Single(await fixture.TaskService.GetTasksAsync(listId, _none));

        Assert.False(task.IsOverdue);
    }
}
