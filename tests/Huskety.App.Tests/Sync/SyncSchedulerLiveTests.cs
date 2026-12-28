using Huskety.App.Application.Account;
using Huskety.App.Application.Sync;

namespace Huskety.App.Tests.Sync;

/// <summary>Im Hintergrund oder bei geschlossenem Fenster ist die Live-Verbindung getrennt (US-408).</summary>
public sealed class SyncSchedulerLiveTests : IDisposable
{
    private readonly SyncFixture _sync = new();
    private readonly FakeSyncEvents _events = new FakeSyncEvents().Then(FakeSyncEvents.OpenWith(0));
    private readonly FakeSyncService _service = new();
    private readonly FakeAccount _account = new();
    private readonly LiveUpdates _live;
    private readonly SyncScheduler _scheduler;

    public SyncSchedulerLiveTests()
    {
        var clock = new StepClock();
        _live = new LiveUpdates(_events, new FakeSyncCredentials(), _sync.Store, _service, clock);
        _scheduler = new SyncScheduler(_service, _account, _live, clock);
    }

    public void Dispose()
    {
        _scheduler.Dispose();
        _live.Dispose();
        _sync.Dispose();
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    [Fact]
    public async Task SetForeground_ImHintergrund_TrenntUndVerbindetImVordergrundNeuMitSofortigemAbgleich()
    {
        _scheduler.Start();
        await WaitUntilAsync(() => _events.Connections == 1 && _service.Runs == 1);

        _scheduler.SetForeground(false);
        await _live.Running.WaitAsync(TimeSpan.FromSeconds(10), _sync.Token);
        _scheduler.SetForeground(true);

        await WaitUntilAsync(() => _events.Connections == 2 && _service.Runs == 2);
    }

    [Fact]
    public async Task SetForeground_VorDemStart_VerbindetNicht()
    {
        _scheduler.SetForeground(false);
        _scheduler.SetForeground(true);
        await Task.Delay(50, _sync.Token);

        Assert.Equal(0, _events.Connections);
        Assert.Equal(0, _service.Runs);
    }

    [Fact]
    public async Task Abmelden_OffeneVerbindung_WirdGetrennt()
    {
        _scheduler.Start();
        await WaitUntilAsync(() => _events.Connections == 1);

        _account.Change(AccountState.LocalOnly);

        await _live.Running.WaitAsync(TimeSpan.FromSeconds(10), _sync.Token);
        Assert.Equal(1, _events.Connections);
    }
}
