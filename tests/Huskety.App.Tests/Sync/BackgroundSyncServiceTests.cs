using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;

namespace Huskety.App.Tests.Sync;

/// <summary>Der Hintergrundabgleich mit dem echten <see cref="SyncService"/>: Fehler des Servers und die gemeinsame Sperre.</summary>
public sealed class BackgroundSyncServiceTests : IDisposable
{
    private static readonly Guid _own = new("00000000-0000-7000-8000-0000000000aa");

    private readonly SyncFixture _sync = new();
    private readonly FakeSyncCredentials _credentials = new();
    private readonly List<string> _order = [];
    private readonly RecordingSyncLog _log = new();

    public void Dispose() => _sync.Dispose();

    private SyncService CreateService(ISyncApi api) =>
        new(_credentials, api, _sync.Adopted(), new FakeDeviceId(_own), new FakeAccount(), _sync.Clock);

    [Theory]
    [InlineData(ApiFailure.Network, SyncErrorKind.Network)]
    [InlineData(ApiFailure.Unauthorized, SyncErrorKind.SessionExpired)]
    [InlineData(ApiFailure.Other, SyncErrorKind.Server)]
    public async Task RunAsync_ServerAntwortetMitFehler_PlantTrotzdemNeuUndProtokolliert(ApiFailure failure, SyncErrorKind expected)
    {
        var api = new FakeSyncApi { OnPull = _ => new ApiResult<PullResponse>(null, failure) };
        using var service = CreateService(api);
        var alarms = new RecordingAlarms(_order);

        await new BackgroundSync(_credentials, service, alarms, _log).RunAsync(_sync.Token);

        Assert.Equal(1, alarms.Reschedules);
        Assert.Contains(expected.ToString(), Assert.Single(_log.Warnings), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SyncAndWaitAsync_AbgleichImVordergrundLaeuft_WartetUndGleichtDanachAbNieGleichzeitig()
    {
        var api = new GatedSyncApi();
        using var service = CreateService(api);
        var foreground = service.SyncNowAsync(_sync.Token);
        await api.FirstPullEntered.Task.WaitAsync(_sync.Token);

        var background = service.SyncAndWaitAsync(_sync.Token);
        await Task.Delay(50, _sync.Token);
        var waited = !background.IsCompleted && api.Pulls == 1;
        api.Release.SetResult();
        await Task.WhenAll(foreground, background);

        Assert.True(waited);
        Assert.Equal(2, api.Pulls);
        Assert.Equal(1, api.MaxParallel);
    }

    [Fact]
    public async Task RunAsync_AbgleichImVordergrundLaeuft_PlantErstNachDessenEnde()
    {
        var api = new GatedSyncApi();
        using var service = CreateService(api);
        var alarms = new RecordingAlarms(_order);
        var foreground = service.SyncNowAsync(_sync.Token);
        await api.FirstPullEntered.Task.WaitAsync(_sync.Token);

        var run = new BackgroundSync(_credentials, service, alarms, _log).RunAsync(_sync.Token);
        await Task.Delay(50, _sync.Token);
        var plannedEarly = alarms.Reschedules;
        api.Release.SetResult();
        await Task.WhenAll(foreground, run);

        Assert.Equal(0, plannedEarly);
        Assert.Equal(1, alarms.Reschedules);
        Assert.Equal(1, api.MaxParallel);
    }

    /// <summary>Haelt den ersten Abruf an, bis der Test ihn freigibt, und zaehlt gleichzeitige Abrufe.</summary>
    private sealed class GatedSyncApi : ISyncApi
    {
        private int _active;

        public TaskCompletionSource FirstPullEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int Pulls { get; private set; }

        public int MaxParallel { get; private set; }

        public Task<ApiResult<PushResponse>> PushAsync(Uri server, string token, PushRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(FakeSyncApi.Accept(request));

        public async Task<ApiResult<PullResponse>> PullAsync(Uri server, string token, long cursor, CancellationToken cancellationToken)
        {
            MaxParallel = Math.Max(MaxParallel, Interlocked.Increment(ref _active));
            Pulls++;
            try
            {
                FirstPullEntered.TrySetResult();
                await Release.Task.WaitAsync(cancellationToken);
                return new ApiResult<PullResponse>(new PullResponse([], 0, false, false), ApiFailure.None);
            }
            finally
            {
                Interlocked.Decrement(ref _active);
            }
        }
    }
}
