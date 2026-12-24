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
    public void HasSettings_OhneEinstellungen_IstFalsch()
    {
        var main = new MainViewModel(new ListsViewModel(null!, null!), new TasksViewModel(null!));

        Assert.False(main.HasSettings);
    }
}
