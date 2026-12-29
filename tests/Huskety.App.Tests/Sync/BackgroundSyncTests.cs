using Huskety.App.Application.Sync;

namespace Huskety.App.Tests.Sync;

public sealed class BackgroundSyncTests
{
    private readonly List<string> _order = [];
    private readonly FakeSyncCredentials _credentials = new();
    private readonly FakeSyncService _sync = new();
    private readonly RecordingSyncLog _log = new();
    private readonly RecordingAlarms _alarms;

    public BackgroundSyncTests()
    {
        _alarms = new RecordingAlarms(_order);
        _sync.OnSyncNow = _ =>
        {
            _order.Add("sync");
            return Task.CompletedTask;
        };
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private BackgroundSync Create() => new(_credentials, _sync, _alarms, _log);

    [Fact]
    public async Task RunAsync_MitKonto_GleichtErstAbUndPlantDannNeu()
    {
        await Create().RunAsync(Token);

        Assert.Equal(["sync", "plan"], _order);
        Assert.Empty(_log.Warnings);
        Assert.Contains(_log.Infos, message => message.Contains("abgeschlossen", StringComparison.Ordinal));
    }

    [Fact]
    public async Task RunAsync_OhneKonto_PlantNurNeu()
    {
        _credentials.Available = false;

        await Create().RunAsync(Token);

        Assert.Equal(["plan"], _order);
        Assert.Equal(0, _sync.Runs);
        Assert.Empty(_log.Warnings);
    }

    [Theory]
    [InlineData(SyncErrorKind.Network)]
    [InlineData(SyncErrorKind.SessionExpired)]
    [InlineData(SyncErrorKind.Server)]
    public async Task RunAsync_AbgleichScheitert_PlantTrotzdemNeuUndProtokolliertDieArt(SyncErrorKind error)
    {
        _sync.OnSyncNow = _ =>
        {
            _order.Add("sync");
            _sync.Set(new SyncStatus(SyncState.Error, false, null, error));
            return Task.CompletedTask;
        };

        await Create().RunAsync(Token);

        Assert.Equal(["sync", "plan"], _order);
        Assert.Contains(error.ToString(), Assert.Single(_log.Warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_AbgleichWirft_PlantTrotzdemNeuOhneWeiterzuwerfen()
    {
        _sync.OnSyncNow = _ => throw new IOException("Datenbank gesperrt");

        await Create().RunAsync(Token);

        Assert.Equal(1, _alarms.Reschedules);
        var warning = Assert.Single(_log.Warnings);
        Assert.Contains(nameof(IOException), warning, StringComparison.Ordinal);
        Assert.DoesNotContain("Datenbank", warning, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RunAsync_AbbruchWaehrendDesAbgleichs_PlantNichtNeu()
    {
        using var cancellation = new CancellationTokenSource();
        _sync.OnSyncNow = token =>
        {
            cancellation.Cancel();
            token.ThrowIfCancellationRequested();
            return Task.CompletedTask;
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().RunAsync(cancellation.Token));

        Assert.Equal(0, _alarms.Reschedules);
    }

    [Fact]
    public async Task RunAsync_AbbruchNachDemAbgleich_PlantNichtNeu()
    {
        using var cancellation = new CancellationTokenSource();
        _sync.OnSyncNow = _ =>
        {
            // Der Abgleich ist gerade fertig, als Android den Auftrag beendet.
            cancellation.Cancel();
            return Task.CompletedTask;
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().RunAsync(cancellation.Token));

        Assert.Equal(0, _alarms.Reschedules);
    }
}
