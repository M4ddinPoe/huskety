using Huskety.App.Application.Scan;
using Huskety.App.Application.Today;
using Huskety.App.Tests.Ai;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.App.ViewModels;
using Huskety.App.ViewModels.Lists;
using Huskety.App.ViewModels.Scan;
using Huskety.App.ViewModels.Tasks;
using Huskety.App.ViewModels.Today;

namespace Huskety.App.Tests.Scan;

public sealed class MainViewModelScanTests
{
    private readonly FakeScanPhotoSource _photos = new() { CanTakePhoto = true };

    private async Task<(MainViewModel Main, ScanViewModel Scan, TodayViewModel Today, ListsViewModel Lists)> CreateAsync(ListFixture fixture)
    {
        var lists = new ListsViewModel(fixture.Service, fixture.Folders);
        await lists.LoadCommand.ExecuteAsync(null);
        var today = new TodayViewModel(new TodayService(fixture.Tasks, fixture.Lists, fixture.Clock), fixture.TaskService, fixture.Clock);
        var service = new ScanService(new FakeSyncCredentials(), new FakeAiApi { AdminConfigured = true }, new FakeScanApi(), new FakeScanImagePreparer());
        var scan = new ScanViewModel(service, _photos);
        var main = new MainViewModel(lists, new TasksViewModel(fixture.TaskService), today) { Scan = scan };
        return (main, scan, today, lists);
    }

    [Fact]
    public async Task Konstruktor_MitScan_StelltKarteUndKnopfBereit()
    {
        using var fixture = await ListFixture.CreateAsync();

        var (main, scan, _, lists) = await CreateAsync(fixture);

        Assert.Same(scan, lists.Scan);
        Assert.True(main.HasScan);
    }

    [Fact]
    public async Task StartCommand_ListeOffen_ZeigtScanStattEditor()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, scan, _, lists) = await CreateAsync(fixture);
        lists.Selected = lists.Inbox;

        await scan.StartCommand.ExecuteAsync(null);

        Assert.True(main.ShowScan);
        Assert.False(main.ShowEditor);
        Assert.False(main.ShowPlaceholder);
        Assert.Null(lists.Selected);
        Assert.False(main.IsListsTab);
    }

    [Fact]
    public async Task StartCommand_SchmalNachHeute_BlendetHeuteAusUndZeigtZurueck()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, scan, today, _) = await CreateAsync(fixture);
        main.IsNarrow = true;
        today.SelectCommand.Execute(null);

        await scan.StartCommand.ExecuteAsync(null);

        Assert.False(today.IsSelected);
        Assert.False(main.ShowToday);
        Assert.False(main.ShowSidebar);
        Assert.True(main.ShowBack);
    }

    [Fact]
    public async Task BackCommand_SchmalMitScan_ZeigtWiederDieListen()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, scan, _, _) = await CreateAsync(fixture);
        main.IsNarrow = true;
        await scan.StartCommand.ExecuteAsync(null);

        main.BackCommand.Execute(null);

        Assert.False(scan.IsSelected);
        Assert.False(main.ShowScan);
        Assert.True(main.ShowSidebar);
        Assert.True(main.IsListsTab);
    }

    [Fact]
    public async Task Selected_ListeNachScan_BlendetScanAus()
    {
        using var fixture = await ListFixture.CreateAsync();
        var (main, scan, _, lists) = await CreateAsync(fixture);
        await scan.StartCommand.ExecuteAsync(null);

        lists.Selected = lists.Inbox;

        Assert.False(scan.IsSelected);
        Assert.False(main.ShowScan);
        Assert.True(main.ShowEditor);
    }
}
