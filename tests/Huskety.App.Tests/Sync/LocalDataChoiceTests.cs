using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Sync;

/// <summary>US-409: Bei der ersten Anmeldung waehlt der Nutzer, ob die lokalen Aufgaben ins Konto uebernommen oder verworfen werden.</summary>
public sealed class LocalDataChoiceTests : IDisposable
{
    private static readonly Guid _own = new("00000000-0000-7000-8000-0000000000aa");
    private static readonly Guid _other = new("00000000-0000-7000-8000-0000000000bb");
    private static readonly Guid _inbox = TodoList.InboxIdFor(LocalUser.Id);

    private readonly SyncFixture _sync = new();
    private readonly FakeSyncApi _api = new();
    private readonly FakeSyncCredentials _credentials = new();

    public LocalDataChoiceTests()
    {
        _sync.Lists.SaveAsync(TodoList.CreateInbox(LocalUser.Id, _sync.Clock), _sync.Token).GetAwaiter().GetResult();
    }

    public void Dispose() => _sync.Dispose();

    private SyncService Create() => new(_credentials, _api, _sync.Store, new FakeDeviceId(_own), new FakeAccount(), _sync.Clock);

    private async Task<TodoList> SaveListAsync(string title)
    {
        var list = TodoList.Create(title, 0, _sync.Clock);
        await _sync.Lists.SaveAsync(list, _sync.Token);
        return list;
    }

    private async Task<TodoTask> SaveTaskAsync(Guid listId, string title = "Milch")
    {
        var task = TodoTask.Create(listId, title, 0, _sync.Clock);
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        return task;
    }

    /// <summary>Ein Konto mit einer Liste "Einkauf" und einer Aufgabe im Eingang (<c>listId = null</c>).</summary>
    private (Guid List, Guid Task) FillAccount()
    {
        var list = Guid.CreateVersion7();
        var task = Guid.CreateVersion7();
        var at = _sync.Clock.GetUtcNow();
        _api.OnPull = cursor => new ApiResult<PullResponse>(
            cursor > 0
                ? new PullResponse([], 7, false, false)
                : new PullResponse(
                [
                    SyncFixture.Pulled("list", list, "name", "Einkauf", at, _other),
                    SyncFixture.Pulled("task", task, "title", "Brot", at, _other),
                    SyncFixture.Pulled("task", task, "listId", null, at, _other),
                ],
                7,
                false,
                false),
            ApiFailure.None);
        return (list, task);
    }

    [Fact]
    public async Task SyncNowAsync_LokaleAufgabenOhneWahl_GleichtNichtAbUndNenntDieAnzahl()
    {
        await SaveTaskAsync(_inbox);
        await SaveTaskAsync(_inbox, "Brot");
        var trashed = await SaveTaskAsync(_inbox, "Alt");
        await _sync.Tasks.SaveAsync(trashed.MarkDeleted(_sync.Clock.GetUtcNow()), _sync.Token);
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        Assert.Equal(2, service.Status.LocalTasks);
        Assert.Empty(_api.Pushes);
        Assert.Empty(_api.Pulls);
    }

    [Fact]
    public async Task SyncNowAsync_NichtsLokal_GleichtOhneNachfrageAb()
    {
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);
        await SaveTaskAsync(_inbox);
        await service.SyncNowAsync(_sync.Token);

        Assert.Null(service.Status.LocalTasks);
        Assert.Single(_api.Pushes);
        Assert.Equal(2, _api.Pulls.Count);
    }

    [Fact]
    public async Task AdoptLocalAsync_LeeresKonto_SendetAlleEintraegeMitIhrenIds()
    {
        var list = await SaveListAsync("Einkauf");
        var inList = await SaveTaskAsync(list.Id);
        var inInbox = await SaveTaskAsync(_inbox, "Brot");
        using var service = Create();
        await service.SyncNowAsync(_sync.Token);

        await service.AdoptLocalAsync(_sync.Token);

        var sent = _api.Pushes.SelectMany(push => push.Changes).ToList();
        Assert.Equal(new[] { list.Id, inList.Id, inInbox.Id }.Order(), sent.Select(change => change.Id).Distinct().Order());
        Assert.Contains(sent, change => change.Id == inInbox.Id && change.Field == "listId" && change.Value.ValueKind == System.Text.Json.JsonValueKind.Null);
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
        Assert.Null(service.Status.LocalTasks);
        Assert.Equal(SyncState.Synced, service.Status.State);
    }

    [Fact]
    public async Task AdoptLocalAsync_GefuelltesKonto_BehaeltGleichnamigeListenGetrenntUndLegtDenEingangZusammen()
    {
        var local = await SaveListAsync("Einkauf");
        var localInbox = await SaveTaskAsync(_inbox);
        var (remote, remoteInbox) = FillAccount();
        using var service = Create();

        await service.AdoptLocalAsync(_sync.Token);

        Assert.Equal("Einkauf", (await _sync.Lists.FindAsync(local.Id, _sync.Token))!.Title.Value);
        Assert.Equal("Einkauf", (await _sync.Lists.FindAsync(remote, _sync.Token))!.Title.Value);
        Assert.NotEqual(local.Id, remote);
        Assert.Equal(_inbox, (await _sync.Tasks.FindAsync(localInbox.Id, _sync.Token))!.ListId.Value);
        Assert.Equal(_inbox, (await _sync.Tasks.FindAsync(remoteInbox, _sync.Token))!.ListId.Value);
        Assert.DoesNotContain(_api.Pushes.SelectMany(push => push.Changes), change => change.Id == _inbox);
    }

    [Fact]
    public async Task AdoptLocalAsync_AbbruchMittenInDerUebernahme_SetztNachNeustartFortOhneErneutZuFragen()
    {
        for (var i = 0; i < 60; i++)
        {
            await SaveTaskAsync(_inbox, $"Aufgabe {i}");
        }

        var serverSaw = new HashSet<Guid>();
        _api.OnPush = request =>
        {
            // Das zweite Paket geht verloren, die App wird danach beendet.
            if (_api.Pushes.Count == 2)
            {
                return new ApiResult<PushResponse>(null, ApiFailure.Network);
            }

            serverSaw.UnionWith(request.Changes.Select(change => change.ChangeId));
            return FakeSyncApi.Accept(request);
        };
        using (var first = Create())
        {
            await first.AdoptLocalAsync(_sync.Token);
            Assert.Equal(SyncState.Error, first.Status.State);
        }

        using var restarted = Create();
        await restarted.SyncNowAsync(_sync.Token);

        Assert.Null(restarted.Status.LocalTasks);
        Assert.Equal(60 * 9, serverSaw.Count);
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
        Assert.Equal(SyncState.Synced, restarted.Status.State);
    }

    [Fact]
    public async Task DiscardLocalAsync_GefuelltesKonto_EntferntLokalesSendetNichtsUndZeigtDasKonto()
    {
        var local = await SaveListAsync("Einkauf");
        var task = await SaveTaskAsync(local.Id);
        var (remote, remoteInbox) = FillAccount();
        using var service = Create();
        var reloads = 0;
        service.RemoteChangesApplied += (_, _) => reloads++;

        await service.DiscardLocalAsync(_sync.Token);

        Assert.Empty(_api.Pushes);
        Assert.Null(await _sync.Lists.FindAsync(local.Id, _sync.Token));
        Assert.Null(await _sync.Tasks.FindAsync(task.Id, _sync.Token));
        Assert.NotNull(await _sync.Lists.FindAsync(_inbox, _sync.Token));
        Assert.NotNull(await _sync.Lists.FindAsync(remote, _sync.Token));
        Assert.Equal(_inbox, (await _sync.Tasks.FindAsync(remoteInbox, _sync.Token))!.ListId.Value);
        Assert.True(reloads > 0);
        Assert.Null(service.Status.LocalTasks);
    }

    [Fact]
    public async Task DiscardLocalAsync_NachDemUebernehmen_EntferntNichts()
    {
        var task = await SaveTaskAsync(_inbox);
        using var service = Create();
        await service.AdoptLocalAsync(_sync.Token);

        await service.DiscardLocalAsync(_sync.Token);

        Assert.NotNull(await _sync.Tasks.FindAsync(task.Id, _sync.Token));
    }

    [Fact]
    public async Task CountUndecidedAsync_NachDemAbmelden_FragtFuerDasNaechsteKontoErneut()
    {
        await SaveTaskAsync(_inbox);
        await _sync.Store.AdoptLocalAsync(SyncFixture.Key, _sync.Token);
        Assert.Null(await _sync.Store.CountUndecidedAsync(SyncFixture.Key, _sync.Token));

        await _sync.Store.ClearAsync(_sync.Token);

        Assert.Equal(1, await _sync.Store.CountUndecidedAsync(SyncFixture.Key, _sync.Token));
    }
}
