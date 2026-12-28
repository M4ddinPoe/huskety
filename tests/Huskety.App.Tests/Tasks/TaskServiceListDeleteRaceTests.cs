using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Tasks;

public sealed class TaskServiceListDeleteRaceTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    [Fact]
    public async Task AddAsync_ListeParallelGeloescht_LegtKeineAktiveAufgabeInGeloeschterListeAn()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.TaskService.AddAsync(list.Id, "Vorhanden", _none);

        var adds = Enumerable.Range(0, 10).Select(i => Task.Run(() => TryAddAsync(fixture, list.Id, i), TestContext.Current.CancellationToken));
        var delete = Task.Run(() => fixture.Service.DeleteAsync(list.Id, _none), TestContext.Current.CancellationToken);
        await Task.WhenAll(adds.Append(delete));

        var deletedAt = (await fixture.Lists.FindAsync(list.Id, _none))!.Deleted.UpdatedAt;
        Assert.All(await fixture.Tasks.ListByListAsync(list.Id, _none), task => Assert.True(task.CreatedAt <= deletedAt));
    }

    [Fact]
    public async Task SetCompletedAsync_ListeBereitsGeloescht_WirftUndSchreibtNichts()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);

        await fixture.Service.DeleteAsync(list.Id, _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.SetCompletedAsync(task.Id, true, _none));
        Assert.False((await fixture.Tasks.FindAsync(task.Id, _none))!.Completed.Value);
    }

    [Fact]
    public async Task AddAsync_ListeBereitsGeloescht_Wirft()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        await fixture.Service.DeleteAsync(list.Id, _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.AddAsync(list.Id, "Milch", _none));
    }

    private static async Task TryAddAsync(ListFixture fixture, Guid listId, int index)
    {
        try
        {
            await fixture.TaskService.AddAsync(listId, $"Aufgabe {index}", _none);
        }
        catch (KeyNotFoundException)
        {
            // Die Liste wurde zuvor geloescht: erwartetes Ergebnis des Rennens.
        }
    }
}
