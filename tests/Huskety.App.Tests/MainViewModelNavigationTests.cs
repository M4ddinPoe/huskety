using Huskety.App.Tests.Lists;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Tasks;

namespace Huskety.App.Tests;

public sealed class MainViewModelNavigationTests
{
    [Fact]
    public async Task RestoreNavigationAsync_GesicherteListe_WaehltSieImNeuenViewModelWieder()
    {
        using var fixture = await ListFixture.CreateAsync();
        var created = await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        var old = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders), new TasksViewModel(fixture.TaskService));
        await old.Lists.RestoreAsync(created.Id);
        var state = old.CaptureNavigation();
        var fresh = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders), new TasksViewModel(fixture.TaskService));

        await fresh.RestoreNavigationAsync(state);

        Assert.Equal(created.Id, fresh.Lists.Selected?.Id);
    }

    [Fact]
    public async Task OpenTaskAsync_AndereListeOffen_OeffnetListeUndAufgabe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var other = await fixture.Service.CreateAsync("Andere", CancellationToken.None);
        var target = await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        var task = await fixture.TaskService.AddAsync(target.Id, "Milch", CancellationToken.None);
        var main = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders), new TasksViewModel(fixture.TaskService));
        await main.Lists.RestoreAsync(other.Id);

        await main.OpenTaskAsync(target.Id, task.Id);

        Assert.Equal(target.Id, main.Lists.Selected?.Id);
        Assert.Equal(task.Id, main.Tasks.Selected?.Id);
        Assert.True(main.ShowTaskDetails);
    }

    [Fact]
    public async Task OpenTaskAsync_OhneAuswahlNachDemStart_OeffnetListeUndAufgabe()
    {
        using var fixture = await ListFixture.CreateAsync();
        var target = await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        var task = await fixture.TaskService.AddAsync(target.Id, "Milch", CancellationToken.None);
        var main = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders), new TasksViewModel(fixture.TaskService));
        await main.RestoreNavigationAsync(null);

        await main.OpenTaskAsync(target.Id, task.Id);

        Assert.Equal(task.Id, main.Tasks.Selected?.Id);
    }

    [Fact]
    public async Task OpenTaskAsync_AufgabeNichtMehrInDerListe_LaesstDieListeOffen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var target = await fixture.Service.CreateAsync("Einkauf", CancellationToken.None);
        var main = new MainViewModel(new ListsViewModel(fixture.Service, fixture.Folders), new TasksViewModel(fixture.TaskService));

        await main.OpenTaskAsync(target.Id, Guid.NewGuid());

        Assert.Equal(target.Id, main.Lists.Selected?.Id);
        Assert.Null(main.Tasks.Selected);
    }

    [Fact]
    public void HasSettings_OhneEinstellungen_IstFalsch()
    {
        var main = new MainViewModel(new ListsViewModel(null!, null!), new TasksViewModel(null!));

        Assert.False(main.HasSettings);
    }
}
