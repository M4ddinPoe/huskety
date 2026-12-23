using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels.Trash;

namespace Huskety.App.Tests.Trash;

public sealed class TrashViewModelTests
{
    private static readonly CancellationToken _ct = CancellationToken.None;

    private static async Task<TrashViewModel> CreateWithDeletedTaskAsync(ListFixture fixture)
    {
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        var task = await fixture.TaskService.AddAsync(list.Id, "Milch", _ct);
        await fixture.TaskService.DeleteAsync(task.Id, _ct);
        var trash = new TrashViewModel(fixture.Trash);
        await trash.ReloadAsync();
        return trash;
    }

    [Fact]
    public async Task EmptyTrashCommand_OhneBestaetigung_LoeschtNichts()
    {
        using var fixture = await ListFixture.CreateAsync();
        var trash = await CreateWithDeletedTaskAsync(fixture);

        trash.EmptyTrashCommand.Execute(null);
        await trash.ReloadAsync();

        Assert.True(trash.IsConfirming);
        Assert.Equal(1, trash.Count);
    }

    [Fact]
    public async Task ConfirmCommand_NachLeeren_LeertDenPapierkorb()
    {
        using var fixture = await ListFixture.CreateAsync();
        var trash = await CreateWithDeletedTaskAsync(fixture);
        trash.EmptyTrashCommand.Execute(null);

        await trash.ConfirmCommand.ExecuteAsync(null);

        Assert.False(trash.IsConfirming);
        Assert.Equal(0, trash.Count);
        Assert.True(trash.IsEmpty);
    }

    [Fact]
    public async Task CancelConfirmCommand_NachLeeren_BehaeltDenInhalt()
    {
        using var fixture = await ListFixture.CreateAsync();
        var trash = await CreateWithDeletedTaskAsync(fixture);
        trash.EmptyTrashCommand.Execute(null);

        trash.CancelConfirmCommand.Execute(null);
        await trash.ConfirmCommand.ExecuteAsync(null);

        Assert.False(trash.IsConfirming);
        Assert.Equal(1, trash.Count);
    }

    [Fact]
    public async Task DeleteForeverCommand_Aufgabe_FragtNachUndLoeschtNachBestaetigung()
    {
        using var fixture = await ListFixture.CreateAsync();
        var trash = await CreateWithDeletedTaskAsync(fixture);
        var id = trash.Tasks[0].Id;

        trash.DeleteForeverCommand.Execute(trash.Tasks[0]);
        Assert.True(trash.IsConfirming);
        Assert.Equal(1, trash.Count);
        await trash.ConfirmCommand.ExecuteAsync(null);

        Assert.False(trash.IsConfirming);
        Assert.Equal(0, trash.Count);
        Assert.True((await fixture.Tasks.FindAsync(id, _ct))!.IsPurged);
    }

    [Fact]
    public async Task DeleteForeverCommand_Liste_LoeschtDieListeEndgueltig()
    {
        using var fixture = await ListFixture.CreateAsync();
        var list = await fixture.Service.CreateAsync("Einkauf", _ct);
        await fixture.Service.DeleteAsync(list.Id, _ct);
        var trash = new TrashViewModel(fixture.Trash);
        await trash.ReloadAsync();

        trash.DeleteForeverCommand.Execute(trash.Lists[0]);
        await trash.ConfirmCommand.ExecuteAsync(null);

        Assert.Equal(0, trash.Count);
        Assert.True((await fixture.Lists.FindAsync(list.Id, _ct))!.IsPurged);
    }

    [Fact]
    public async Task RestoreCommand_Aufgabe_ZeigtSieNichtMehrImPapierkorb()
    {
        using var fixture = await ListFixture.CreateAsync();
        var trash = await CreateWithDeletedTaskAsync(fixture);
        var restored = false;
        trash.Restored += () => restored = true;

        await trash.RestoreCommand.ExecuteAsync(trash.Tasks[0]);

        Assert.True(restored);
        Assert.Equal(0, trash.Count);
    }

    [Fact]
    public async Task RestoreCommand_AufgabeSchonZurueckgeholt_LoestRestoredNichtAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var trash = await CreateWithDeletedTaskAsync(fixture);
        var stale = trash.Tasks[0];
        await trash.RestoreCommand.ExecuteAsync(stale);
        var restored = false;
        trash.Restored += () => restored = true;

        await trash.RestoreCommand.ExecuteAsync(stale);

        Assert.True(trash.ActionFailed);
        Assert.False(restored);
    }

    [Fact]
    public async Task ReloadAsync_LadenScheitert_ZeigtFehlerStattLeeremPapierkorb()
    {
        var trash = new TrashViewModel(new FailingTrashService());

        await trash.ReloadAsync();

        Assert.True(trash.LoadFailed);
        Assert.False(trash.IsEmpty);
        Assert.Equal(0, trash.Count);
    }

    [Fact]
    public async Task InitializeAsync_AbgelaufenerEintrag_RaeumtBeimStartAuf()
    {
        using var fixture = await ListFixture.CreateAsync();
        var trash = await CreateWithDeletedTaskAsync(fixture);
        fixture.Clock.Advance(TimeSpan.FromDays(31));

        await trash.InitializeAsync();

        Assert.Equal(0, trash.Count);
    }
}
