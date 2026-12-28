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

        Assert.Empty(await fixture.Tasks.ListActiveByListAsync(list.Id, _none));
    }

    [Fact]
    public async Task SetCompletedAsync_ListeBereitsGeloescht_WirftUndSchreibtNichts()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Liste", _none);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _none);

        await fixture.Service.DeleteAsync(list.Id, _none);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.TaskService.SetCompletedAsync(task.Id, true, _none));
        Assert.Empty(await fixture.Tasks.ListActiveByListAsync(list.Id, _none));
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
