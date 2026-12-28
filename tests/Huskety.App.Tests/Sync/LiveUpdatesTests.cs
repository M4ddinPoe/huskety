using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Tests.Sync;

/// <summary>Live-Aktualisierung (US-408): Meldungen des Servers loesen den Abgleich aus, Abbrueche das Wiederverbinden.</summary>
public sealed class LiveUpdatesTests : IDisposable
{
    private const string _key = "server|anna";

    private readonly SyncFixture _sync = new();
    private readonly FakeSyncEvents _events = new();
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeSyncService _service = new();
    private readonly StepClock _clock = new();

    public void Dispose() => _sync.Dispose();

    private LiveUpdates Create() => new(_events, _credentials, _sync.Store, _service, _clock);

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (!condition())
        {
            await Task.Delay(10, timeout.Token);
        }
    }

    private async Task SaveCursorAsync(long cursor) =>
        await _sync.Store.ApplyPullAsync(_key, [], cursor, Guid.NewGuid(), new HashSet<FieldRef>(), _sync.Token);

    /// <summary>Loest die naechsten Wartezeiten aus und liefert ihre Laenge in Sekunden.</summary>
    private async Task<List<double>> RetriesAsync(int count)
    {
        var delays = new List<double>();
        for (var i = 0; i < count; i++)
        {
            var timer = await _clock.NextTimerAsync();
            delays.Add(timer.DueTime.TotalSeconds);
            timer.Fire();
        }

        return delays;
    }

    [Fact]
    public async Task Connect_ServerMeldetNichtAbgeholteAenderungen_GleichtSofortAb()
    {
        await SaveCursorAsync(3);
        _events.Then(FakeSyncEvents.OpenWith(7));
        using var live = Create();

        live.Connect();

        await WaitUntilAsync(() => _service.Runs == 1);
        live.Disconnect();
        await live.Running;
    }

    [Fact]
    public async Task Connect_GemeldeteNummerSchonAbgeholt_GleichtNichtAb()
    {
        await SaveCursorAsync(7);
        var delivered = new TaskCompletionSource();
        _events.Then(FakeSyncEvents.OpenWith(7, delivered));
        using var live = Create();

        live.Connect();
        await delivered.Task.WaitAsync(TimeSpan.FromSeconds(10), _sync.Token);
        live.Disconnect();
        await live.Running;

        Assert.Equal(0, _service.Runs);
    }

    [Fact]
    public async Task Connect_ServerNichtErreichbar_VerbindetNach1_2_4BisHoechstens60SekundenNeu()
    {
        _events.Then(ApiFailure.Network);
        using var live = Create();

        live.Connect();
        var delays = await RetriesAsync(8);
        await WaitUntilAsync(() => _events.Connections == 9);
        live.Disconnect();
        await live.Running;

        Assert.Equal([1, 2, 4, 8, 16, 32, 60, 60], delays);
    }

    [Fact]
    public async Task Connect_ServerNeustartNachAufgebauterVerbindung_VerbindetNach1SekundeNeuUndMeldetDenStand()
    {
        await SaveCursorAsync(3);
        _events
            .Then(ApiFailure.Network)
            .Then(async (onChanges, _) =>
            {
                await onChanges(3);
                return ApiFailure.None;
            })
            .Then(ApiFailure.Network)
            .Then(FakeSyncEvents.OpenWith(9));
        using var live = Create();

        live.Connect();
        var delays = await RetriesAsync(3);
        await WaitUntilAsync(() => _service.Runs == 1);
        live.Disconnect();
        await live.Running;

        Assert.Equal([1, 1, 2], delays);
        Assert.Equal(4, _events.Connections);
    }

    [Fact]
    public async Task Disconnect_OffeneVerbindung_WirdGetrenntUndNichtNeuVerbunden()
    {
        _events.Then(FakeSyncEvents.OpenWith(0));
        using var live = Create();
        live.Connect();
        await WaitUntilAsync(() => _events.Connections == 1);

        live.Disconnect();
        await live.Running.WaitAsync(TimeSpan.FromSeconds(10), _sync.Token);

        Assert.Equal(1, _events.Connections);
        Assert.False(_clock.HasPendingTimer);
    }

    [Fact]
    public async Task Connect_AnmeldungAbgelehnt_VerbindetNichtNeuUndUeberlaesstDieMeldungDemAbgleich()
    {
        _events.Then(ApiFailure.Unauthorized);
        using var live = Create();

        live.Connect();
        await live.Running.WaitAsync(TimeSpan.FromSeconds(10), _sync.Token);

        Assert.Equal(1, _events.Connections);
        Assert.Equal(1, _service.Runs);
        Assert.False(_clock.HasPendingTimer);
    }

    [Fact]
    public async Task Connect_OhneKonto_VerbindetNicht()
    {
        _credentials.Available = false;
        using var live = Create();

        live.Connect();
        await live.Running.WaitAsync(TimeSpan.FromSeconds(10), _sync.Token);

        Assert.Equal(0, _events.Connections);
    }
}
