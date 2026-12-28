using Huskety.App.Application.Today;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Sync;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests;

/// <summary>Live-Aktualisierung (US-408): Aenderungen anderer Geraete erscheinen ohne eigenes Zutun.</summary>
public sealed class MainViewModelRemoteTests
{
    private static readonly CancellationToken _none = CancellationToken.None;

    private static async Task<MainViewModel> CreateAsync(ListFixture fixture, SyncIndicatorViewModel? sync = null)
    {
        var list = await fixture.Service.CreateAsync("Einkauf", _none);
        await fixture.TaskService.AddAsync(list.Id, "Milch", _none);
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var tasks = new TasksViewModel(fixture.TaskService, fixture.NoteService, fixture.ReminderService, clock: fixture.Clock);
        var today = new TodayViewModel(new TodayService(fixture.Tasks, fixture.Lists, fixture.Clock), fixture.TaskService, fixture.Clock);
        await today.ReloadAsync();
        return new MainViewModel(lists, tasks, today, sync: sync);
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private static async Task<TaskItemViewModel> OpenTaskAsync(MainViewModel main)
    {
        main.Lists.Selected = main.Lists.Items[0];
        await WaitUntilAsync(() => main.Tasks.Items.Count == 1);
        main.Tasks.SelectCommand.Execute(main.Tasks.Items[0]);
        await WaitUntilAsync(() => main.Tasks.Items[0].Note!.IsOpen);
        return main.Tasks.Items[0];
    }

    [Fact]
    public async Task ShowRemoteChangesAsync_AufgabeVonAnderemGeraet_ErscheintUndDieAuswahlBleibt()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        var milk = await OpenTaskAsync(main);
        var list = main.Lists.Selected!;

        // So legt der Abgleich eine Aufgabe eines anderen Geraets ab: direkt in der lokalen Datenbank.
        await fixture.TaskService.AddAsync(list.Id, "Brot", _none);
        await main.ShowRemoteChangesAsync();

        Assert.Equal(["Brot", "Milch"], main.Tasks.Items.Select(item => item.Title).Order());
        Assert.Equal(milk.Id, main.Tasks.Selected?.Id);
        Assert.Equal(list.Id, main.Lists.Selected?.Id);
        Assert.True(main.ShowTaskDetails);
        Assert.Equal(2, main.Lists.Selected!.TaskCount);
    }

    [Fact]
    public async Task ShowRemoteChangesAsync_NeueListeVonAnderemGeraet_ErscheintInDerUebersicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        main.Lists.Selected = main.Lists.Items[0];

        await fixture.Service.CreateAsync("Arbeit", _none);
        await main.ShowRemoteChangesAsync();

        Assert.Contains(main.Lists.AllLists, list => list.Name == "Arbeit");
        Assert.Equal("Einkauf", main.Lists.Selected?.Name);
    }

    [Fact]
    public async Task ShowRemoteChangesAsync_TitelWirdGeradeBearbeitet_UeberschreibtDieEingabeNicht()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        var milk = await OpenTaskAsync(main);
        milk.BeginRenameCommand.Execute(null);
        milk.EditTitle = "Hafermi";

        await fixture.TaskService.AddAsync(main.Lists.Selected!.Id, "Brot", _none);
        await main.ShowRemoteChangesAsync();

        Assert.Same(milk, Assert.Single(main.Tasks.Items));
        Assert.True(milk.IsEditing);
        Assert.Equal("Hafermi", milk.EditTitle);
    }

    [Fact]
    public async Task ShowRemoteChangesAsync_NachDemUmbenennen_ZeigtDieAufgeschobeneAenderung()
    {
        using var fixture = await ListFixture.CreateAsync();
        var main = await CreateAsync(fixture);
        var milk = await OpenTaskAsync(main);
        milk.BeginRenameCommand.Execute(null);
        await fixture.TaskService.AddAsync(main.Lists.Selected!.Id, "Brot", _none);
        await main.ShowRemoteChangesAsync();

        milk.EditTitle = "Hafermilch";
        await milk.CommitRenameCommand.ExecuteAsync(null);

        await WaitUntilAsync(() => main.Tasks.Items.Count == 2);
        Assert.Contains(main.Tasks.Items, item => item.Title == "Hafermilch");
    }

    [Fact]
    public async Task RemoteChangesApplied_AbgleichUebernimmtFremdeAenderungen_LaedtDieAnsichtenNeu()
    {
        using var fixture = await ListFixture.CreateAsync();
        var sync = new FakeSyncService();
        using var indicator = new SyncIndicatorViewModel(sync, new FakeAccount(), fixture.Clock);
        var main = await CreateAsync(fixture, indicator);

        await fixture.Service.CreateAsync("Arbeit", _none);
        sync.ApplyRemote();

        await WaitUntilAsync(() => main.Lists.AllLists.Any(list => list.Name == "Arbeit"));
    }
}
