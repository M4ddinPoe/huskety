using Huskety.App.Tests.Lists;

namespace Huskety.App.Tests.Trash;

/// <summary>Eine geloeschte Liste aendert ihre Aufgaben nicht; "im Papierkorb" ist eine Leseregel (US-407).</summary>
public sealed class TrashedListTests
{
    private static readonly CancellationToken _ct = CancellationToken.None;

    [Fact]
    public async Task DeleteAsync_ListeMitAufgaben_SchreibtNichtsInDieAufgaben()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        var before = await fixture.Tasks.FindAsync(task.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        await fixture.Service.DeleteAsync(list.Id, _ct);

        Assert.Equal(before, await fixture.Tasks.FindAsync(task.Id, _ct));
    }

    [Fact]
    public async Task RestoreListAsync_ListeMitAufgaben_SchreibtNichtsInDieAufgabenUndSieSindWiederDa()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);
        var before = await fixture.Tasks.FindAsync(task.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));

        await fixture.Trash.RestoreListAsync(list.Id, _ct);

        Assert.Equal(before, await fixture.Tasks.FindAsync(task.Id, _ct));
        Assert.Equal(["Milch"], (await fixture.TaskService.GetTasksAsync(list.Id, _ct)).Select(t => t.Title));
    }

    [Fact]
    public async Task GetTrashAsync_ListeMitSelbstGeloeschterAufgabe_ZaehltNurDieNichtGeloeschten()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        var gone = await fixture.TaskService.AddAsync(list.Id, "Brot", _ct);
        await fixture.TaskService.DeleteAsync(gone.Id, _ct);
        fixture.Clock.Advance(TimeSpan.FromMinutes(1));
        await fixture.Service.DeleteAsync(list.Id, _ct);

        var trash = await fixture.Trash.GetTrashAsync(_ct);

        Assert.Equal(1, Assert.Single(trash.Lists).TaskCount);
        Assert.Equal("Brot", Assert.Single(trash.Tasks).Title);
    }

    [Fact]
    public async Task RestoreTaskAsync_AufgabeNurMitListeImPapierkorb_WirftNotFound()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);

        await Assert.ThrowsAsync<KeyNotFoundException>(() => fixture.Trash.RestoreTaskAsync(task.Id, _ct));
    }
}
