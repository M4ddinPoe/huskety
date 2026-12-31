using Huskety.Server.Application.Status;
using Huskety.Server.Application.Sync;

namespace Huskety.Server.Tests.Status;

/// <summary>Das Aufraeumen merkt sich seinen letzten Lauf im Speicher, mit Ergebnis und nur der Fehlerart.</summary>
public sealed class MaintenanceRunTests
{
    private static readonly CancellationToken _ct = TestContext.Current.CancellationToken;

    private static SyncMaintenanceUseCase Create(bool fail, MaintenanceRunLog log)
    {
        var stores = new FakeMaintenanceStores(fail);
        return new SyncMaintenanceUseCase(stores, stores, log, new FixedTimeProvider());
    }

    [Fact]
    public void Last_VorDemErstenLauf_IstLeer()
    {
        Assert.Null(new MaintenanceRunLog().Last);
    }

    [Fact]
    public async Task RunAsync_Erfolgreich_MerktZeitpunktUndErfolg()
    {
        var log = new MaintenanceRunLog();

        await Create(fail: false, log).RunAsync(_ct);

        Assert.Equal(new MaintenanceRun(new FixedTimeProvider().GetUtcNow(), Succeeded: true, ErrorKind: null), log.Last);
    }

    [Fact]
    public async Task RunAsync_Fehler_MerktNurDieFehlerartUndWirftWeiter()
    {
        var log = new MaintenanceRunLog();

        await Assert.ThrowsAsync<TimeoutException>(() => Create(fail: true, log).RunAsync(_ct));

        Assert.NotNull(log.Last);
        Assert.False(log.Last.Succeeded);
        Assert.Equal(nameof(TimeoutException), log.Last.ErrorKind);
    }

    [Fact]
    public async Task RunAsync_FehlerNachErfolg_UeberschreibtDenLetztenLauf()
    {
        var log = new MaintenanceRunLog();
        await Create(fail: false, log).RunAsync(_ct);

        await Assert.ThrowsAsync<TimeoutException>(() => Create(fail: true, log).RunAsync(_ct));

        Assert.False(log.Last?.Succeeded);
    }
}
