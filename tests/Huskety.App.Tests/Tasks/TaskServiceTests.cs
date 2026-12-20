using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Tasks;

public sealed class TaskServiceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task AddAsync_ZweiAufgaben_SindInAnlegereihenfolge()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);

        await fixture.TaskService.AddAsync(list.Id, " Milch ", _none);
        await fixture.TaskService.AddAsync(list.Id, "Brot", _none);

        var tasks = await fixture.TaskService.GetTasksAsync(list.Id, _none);
        Assert.Equal(["Milch", "Brot"], tasks.Select(task => task.Title));
    }

    [Fact]
    public async Task AddAsync_LeererTitel_WirftArgumentException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);

        await Assert.ThrowsAsync<ArgumentException>(() => fixture.TaskService.AddAsync(list.Id, "  ", _none));
    }

    [Fact]
    public async Task AddAsync_UnbekannteListe_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.AddAsync(Guid.NewGuid(), "x", _none));
    }

    [Fact]
    public async Task SetCompletedAsync_AbhakenUndZurueck_WirdGespeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);

        await fixture.TaskService.SetCompletedAsync(task.Id, true, _none);
        var done = (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Single();
        await fixture.TaskService.SetCompletedAsync(task.Id, false, _none);
        var open = (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Single();

        Assert.True(done.Completed);
        Assert.False(open.Completed);
    }

    [Fact]
    public async Task RenameAsync_NeuerTitel_WirdGespeichert()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);

        await fixture.TaskService.RenameAsync(task.Id, " Hafermilch ", _none);

        var stored = (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Single();
        Assert.Equal("Hafermilch", stored.Title);
    }

    [Fact]
    public async Task DeleteAsync_Aufgabe_BleibtAlsLoeschmarkierungErhalten()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);

        await fixture.TaskService.DeleteAsync(task.Id, _none);

        Assert.Empty(await fixture.TaskService.GetTasksAsync(list.Id, _none));
        var stored = await fixture.Tasks.FindAsync(task.Id, _none);
        Assert.True(stored!.Deleted.Value);
    }

    [Fact]
    public async Task RenameAsync_GeloeschteAufgabe_WirftKeyNotFoundException()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        await fixture.TaskService.DeleteAsync(task.Id, _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.RenameAsync(task.Id, "x", _none));
    }
}
