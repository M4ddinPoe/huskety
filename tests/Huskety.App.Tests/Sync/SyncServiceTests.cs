using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Sync;

public sealed class SyncServiceTests : IDisposable
{
    private static readonly Guid _own = new("00000000-0000-7000-8000-0000000000aa");
    private static readonly Guid _other = new("00000000-0000-7000-8000-0000000000bb");

    private readonly SyncFixture _sync = new();
    private readonly FakeSyncApi _api = new();
    private readonly FakeSyncCredentials _credentials = new();

    public void Dispose() => _sync.Dispose();

    private SyncService Create() => new(_credentials, _api, _sync.Store, new FakeDeviceId(_own), new FakeAccount(), _sync.Clock);

    private Task<TodoTask> SaveTaskAsync(string title = "Milch")
    {
        var task = TodoTask.Create(TodoList.InboxIdFor(LocalUser.Id), title, 0, _sync.Clock);
        return _sync.Tasks.SaveAsync(task, _sync.Token).ContinueWith(_ => task, TaskScheduler.Default);
    }

    [Fact]
    public async Task SyncNowAsync_LokaleAenderungen_SendetErstUndHoltDannAb()
    {
        var order = new List<string>();
        _api.OnPush = request =>
        {
            order.Add("push");
            return FakeSyncApi.Accept(request);
        };
        _api.OnPull = _ =>
        {
            order.Add("pull");
            return new ApiResult<PullResponse>(new PullResponse([], 5, false, false), ApiFailure.None);
        };
        await SaveTaskAsync();
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        Assert.Equal(["push", "pull"], order);
        Assert.Equal(SyncState.Synced, service.Status.State);
        Assert.Equal(_sync.Clock.GetUtcNow(), service.Status.LastSyncAt);
        Assert.Equal(5, (await _sync.Store.GetCheckpointAsync("server|anna", _sync.Token)).Cursor);
    }

    [Fact]
    public async Task SyncNowAsync_AbbruchNachDemSendenVorDerBestaetigung_SendetErneutOhneDoppelung()
    {
        var serverSaw = new Dictionary<Guid, int>();
        var lostAnswer = true;
        _api.OnPush = request =>
        {
            foreach (var change in request.Changes)
            {
                serverSaw[change.ChangeId] = serverSaw.GetValueOrDefault(change.ChangeId) + 1;
            }

            // Der Server hat gespeichert, die Antwort kommt nie an.
            var answer = lostAnswer ? new ApiResult<PushResponse>(null, ApiFailure.Network) : FakeSyncApi.Accept(request);
            lostAnswer = false;
            return answer;
        };
        await SaveTaskAsync();
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);
        Assert.Equal(SyncState.Error, service.Status.State);
        Assert.Equal(9, await _sync.Store.CountPendingAsync(_sync.Token));
        await service.SyncNowAsync(_sync.Token);

        Assert.Equal(2, _api.Pushes.Count);
        Assert.Equal(_api.Pushes[0].Changes.Select(change => change.ChangeId), _api.Pushes[1].Changes.Select(change => change.ChangeId));
        Assert.Equal(9, serverSaw.Count);
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
        Assert.Equal(SyncState.Synced, service.Status.State);
    }

    [Fact]
    public async Task SyncNowAsync_Push_TraegtDieEchteGeraeteIdUndNieGuidEmpty()
    {
        await SaveTaskAsync();
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        var request = Assert.Single(_api.Pushes);
        Assert.Equal(_own.ToString("D"), request.DeviceId);
        Assert.NotEqual(Guid.Empty.ToString("D"), request.DeviceId);
        Assert.All(request.Changes, change => Assert.NotEqual(Guid.Empty, change.ChangeId));
    }

    [Fact]
    public async Task SyncNowAsync_GeraetUeber90TageOffline_BekommtVollstandUndBehaeltUngesendetes()
    {
        await _sync.Store.ApplyPullAsync("server|anna", [], 40, _own, new HashSet<FieldRef>(), _sync.Token);
        var oldId = Guid.CreateVersion7();
        await _sync.Tasks.SaveAsync(TodoTask.Create(Guid.NewGuid(), "Alt", 0, _sync.Clock) with { Id = oldId }, _sync.Token);
        await _sync.DrainAsync();
        var unsent = TodoTask.Create(TodoList.InboxIdFor(LocalUser.Id), "Nur lokal", 0, _sync.Clock);
        var freshId = Guid.CreateVersion7();
        var at = _sync.Clock.GetUtcNow();
        _api.OnPull = cursor =>
        {
            if (cursor != 40)
            {
                return new ApiResult<PullResponse>(
                    new PullResponse([SyncFixture.Pulled("task", freshId, "title", "Neu", at, _other)], 90, false, false), ApiFailure.None);
            }

            // Waehrend des Abgleichs legt der Nutzer eine Aufgabe an: Sie ist noch nicht gesendet und muss den Neuanfang ueberleben.
            _sync.Tasks.SaveAsync(unsent, _sync.Token).GetAwaiter().GetResult();
            return new ApiResult<PullResponse>(new PullResponse([], 0, false, true), ApiFailure.None);
        };
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        Assert.Equal([40L, 0L], _api.Pulls);
        Assert.Null(await _sync.Tasks.FindAsync(oldId, _sync.Token));
        Assert.NotNull(await _sync.Tasks.FindAsync(unsent.Id, _sync.Token));
        Assert.Equal("Neu", (await _sync.Tasks.FindAsync(freshId, _sync.Token))!.Title.Value);
        Assert.Equal(90, (await _sync.Store.GetCheckpointAsync("server|anna", _sync.Token)).Cursor);
    }

    [Fact]
    public async Task SyncNowAsync_DauerhaftesResetVomServer_MeldetFehlerStattEndlosschleife()
    {
        _api.OnPull = _ => new ApiResult<PullResponse>(new PullResponse([], 0, false, true), ApiFailure.None);
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        Assert.Equal(SyncState.Error, service.Status.State);
        Assert.Equal(SyncErrorKind.Server, service.Status.Error);
    }

    [Fact]
    public async Task SyncNowAsync_AbgelehnteAenderung_HoltServerstandUndMeldetAblehnung()
    {
        var task = await SaveTaskAsync();
        _api.OnPush = request => new ApiResult<PushResponse>(
            new PushResponse(request.Changes.Select(change => new ChangeResult(
                change.ChangeId, change.Field == "title" ? SyncKinds.Rejected : SyncKinds.Accepted, change.Field == "title" ? "invalidValue" : null)).ToList()),
            ApiFailure.None);
        var older = task.Title.UpdatedAt.AddMinutes(-5);
        _api.OnPull = _ => new ApiResult<PullResponse>(
            new PullResponse([SyncFixture.Pulled("task", task.Id, "title", "Serverstand", older, _other)], 3, false, false), ApiFailure.None);
        using var service = Create();
        IReadOnlyList<SyncRejection>? reported = null;
        service.Rejected += (_, rejections) => reported = rejections;

        await service.SyncNowAsync(_sync.Token);

        Assert.Equal("title", Assert.Single(reported!).Field);
        Assert.Equal("Serverstand", (await _sync.Tasks.FindAsync(task.Id, _sync.Token))!.Title.Value);
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
    }

    [Fact]
    public async Task SyncNowAsync_AbgelehntUndPullBrichtAb_HoltServerstandImNaechstenLauf()
    {
        var task = await SaveTaskAsync();
        _api.OnPush = request => new ApiResult<PushResponse>(
            new PushResponse(request.Changes.Select(change => new ChangeResult(
                change.ChangeId, change.Field == "title" ? SyncKinds.Rejected : SyncKinds.Accepted, change.Field == "title" ? "invalidValue" : null)).ToList()),
            ApiFailure.None);
        var older = task.Title.UpdatedAt.AddMinutes(-5);
        var failPull = true;
        _api.OnPull = _ =>
        {
            if (failPull)
            {
                failPull = false;
                return new ApiResult<PullResponse>(null, ApiFailure.Network);
            }

            return new ApiResult<PullResponse>(
                new PullResponse([SyncFixture.Pulled("task", task.Id, "title", "Serverstand", older, _other)], 3, false, false), ApiFailure.None);
        };
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);
        await service.SyncNowAsync(_sync.Token);

        Assert.Equal("Serverstand", (await _sync.Tasks.FindAsync(task.Id, _sync.Token))!.Title.Value);
    }

    [Fact]
    public async Task SyncNowAsync_TokenAbgelehnt_MarkiertAnmeldungAlsAbgelaufen()
    {
        await SaveTaskAsync();
        _api.OnPush = _ => new ApiResult<PushResponse>(null, ApiFailure.Unauthorized);
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        Assert.True(_credentials.Expired);
        Assert.Equal(SyncErrorKind.SessionExpired, service.Status.Error);
    }

    [Fact]
    public async Task SyncNowAsync_ServerNichtErreichbar_ZeigtFehlerUndBehaeltDieWarteschlange()
    {
        await SaveTaskAsync();
        _api.OnPush = _ => new ApiResult<PushResponse>(null, ApiFailure.Network);
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        Assert.Equal(new SyncStatus(SyncState.Error, false, null, SyncErrorKind.Network), service.Status);
        Assert.Equal(9, await _sync.Store.CountPendingAsync(_sync.Token));
    }

    [Fact]
    public async Task RefreshStatusAsync_VorgemerkteAenderungen_ZeigtAusstehend()
    {
        await SaveTaskAsync();
        using var service = Create();

        await service.RefreshStatusAsync(_sync.Token);

        Assert.Equal(SyncState.Pending, service.Status.State);
    }
}
