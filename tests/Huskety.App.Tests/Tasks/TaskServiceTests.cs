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
    public async Task AddAsync_ParalleleAufrufe_VergebenEindeutigeAufsteigendeSortierung()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);

        await Task.WhenAll(Enumerable.Range(0, 20).Select(i =>
            Task.Run(() => fixture.TaskService.AddAsync(list.Id, $"Aufgabe {i}", _none), TestContext.Current.CancellationToken)));

        var stored = await fixture.Tasks.ListActiveByListAsync(list.Id, _none);
        Assert.Equal(20, stored.Select(task => task.SortOrder.Value).Distinct().Count());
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
    public async Task UpdateAsync_ParalleleAenderungen_UeberschreibenEinanderNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        for (var i = 0; i < 20; i++)
        {
            var task = await fixture.TaskService.AddAsync(list.Id, $"Alt {i}", _none);

            await Task.WhenAll(
                Task.Run(() => fixture.TaskService.RenameAsync(task.Id, $"Neu {i}", _none), TestContext.Current.CancellationToken),
                Task.Run(() => fixture.TaskService.SetCompletedAsync(task.Id, true, _none), TestContext.Current.CancellationToken));

            var stored = (await fixture.TaskService.GetTasksAsync(list.Id, _none)).Single(other => other.Id == task.Id);
            Assert.Equal($"Neu {i}", stored.Title);
            Assert.True(stored.Completed);
        }
    }

    [Fact]
    public async Task DeleteAsync_ParallelZuRename_BleibtGeloescht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        for (var i = 0; i < 20; i++)
        {
            var task = await fixture.TaskService.AddAsync(list.Id, $"Alt {i}", _none);

            var rename = Task.Run(() => fixture.TaskService.RenameAsync(task.Id, $"Neu {i}", _none), TestContext.Current.CancellationToken);
            var delete = Task.Run(() => fixture.TaskService.DeleteAsync(task.Id, _none), TestContext.Current.CancellationToken);
            await Task.WhenAny(Task.WhenAll(rename, delete));
            await delete;

            Assert.True((await fixture.Tasks.FindAsync(task.Id, _none))!.Deleted.Value);
        }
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
