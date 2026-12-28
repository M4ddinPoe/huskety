using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Sync;

/// <summary>Festlegung "Antwort auf Push": Abgelehnte Aenderungen bleiben in der Liste "Nicht abgeglichen", bis der Nutzer entscheidet.</summary>
public sealed class SyncRejectionTests : IDisposable
{
    private static readonly Guid _own = new("00000000-0000-7000-8000-0000000000aa");
    private static readonly Guid _other = new("00000000-0000-7000-8000-0000000000bb");

    private readonly SyncFixture _sync = new();
    private readonly FakeSyncApi _api = new();
    private readonly FakeSyncCredentials _credentials = new();
    private bool _rejectTitle = true;
    private string _reason = "invalidValue";
    private bool _pullFails;

    public void Dispose() => _sync.Dispose();

    private SyncService Create() => new(_credentials, _api, _sync.Adopted(), new FakeDeviceId(_own), new FakeAccount(), _sync.Clock);

    private async Task<TodoTask> SetUpAsync()
    {
        var task = TodoTask.Create(TodoList.InboxIdFor(LocalUser.Id), "Milch", 0, _sync.Clock);
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        _api.OnPush = request => new ApiResult<PushResponse>(
            new PushResponse(request.Changes.Select(Answer).ToList()), ApiFailure.None);
        var older = task.Title.UpdatedAt.AddMinutes(-5);
        _api.OnPull = _ => _pullFails
            ? new ApiResult<PullResponse>(null, ApiFailure.Network)
            : new ApiResult<PullResponse>(
                new PullResponse([SyncFixture.Pulled("task", task.Id, "title", "Serverstand", older, _other)], 3, false, false), ApiFailure.None);
        return task;
    }

    private ChangeResult Answer(SyncChange change) => _rejectTitle && change.Field == "title"
        ? new ChangeResult(change.ChangeId, SyncKinds.Rejected, _reason)
        : new ChangeResult(change.ChangeId, SyncKinds.Accepted, null);

    private async Task<string> TitleAsync(Guid id) => (await _sync.Tasks.FindAsync(id, _sync.Token))!.Title.Value;

    [Fact]
    public async Task SyncNowAsync_NichtEndgueltigAbgelehnt_BleibtMitGrundInDerListeUndLokalerWertBleibt()
    {
        var task = await SetUpAsync();
        using var service = Create();

        await service.SyncNowAsync(_sync.Token);

        var rejection = Assert.Single(await service.GetUnsyncedAsync(_sync.Token));
        Assert.Equal(("title", "invalidValue"), (rejection.Field, rejection.Reason));
        Assert.Equal(1, service.Status.Unsynced);
        Assert.Equal("Milch", await TitleAsync(task.Id));
    }

    [Fact]
    public async Task SyncNowAsync_NichtEndgueltigAbgelehnt_SendetNichtErneutUndMeldetKeinAutomatischesVerwerfen()
    {
        await SetUpAsync();
        using var service = Create();
        var discarded = new List<SyncRejection>();
        service.Discarded += (_, rejections) => discarded.AddRange(rejections);

        await service.SyncNowAsync(_sync.Token);
        await service.SyncNowAsync(_sync.Token);

        Assert.Empty(discarded);
        Assert.Single(_api.Pushes.SelectMany(push => push.Changes), change => change.Field == "title");
    }

    [Fact]
    public async Task SyncNowAsync_NachNeustart_ListeBleibtErhalten()
    {
        await SetUpAsync();
        using (var first = Create())
        {
            await first.SyncNowAsync(_sync.Token);
        }

        using var restarted = Create();
        await restarted.RefreshStatusAsync(_sync.Token);

        Assert.Single(await restarted.GetUnsyncedAsync(_sync.Token));
        Assert.Equal(1, restarted.Status.Unsynced);
    }

    [Fact]
    public async Task RetryAsync_AbgelehnteAenderung_SendetLokalenWertErneutUndLeertDieListe()
    {
        var task = await SetUpAsync();
        using var service = Create();
        await service.SyncNowAsync(_sync.Token);
        _rejectTitle = false;

        await service.RetryAsync(Assert.Single(await service.GetUnsyncedAsync(_sync.Token)), _sync.Token);

        var resent = Assert.Single(_api.Pushes.SelectMany(push => push.Changes).Where(change => change.Field == "title").Skip(1));
        Assert.Equal("Milch", resent.Value.GetString());
        Assert.Empty(await service.GetUnsyncedAsync(_sync.Token));
        Assert.Equal("Milch", await TitleAsync(task.Id));
    }

    [Fact]
    public async Task RetryAsync_ErneutAbgelehnt_BleibtInDerListe()
    {
        await SetUpAsync();
        using var service = Create();
        await service.SyncNowAsync(_sync.Token);

        await service.RetryAsync(Assert.Single(await service.GetUnsyncedAsync(_sync.Token)), _sync.Token);

        Assert.Single(await service.GetUnsyncedAsync(_sync.Token));
    }

    [Fact]
    public async Task DiscardAsync_AbgelehnteAenderung_HoltServerstandUndLeertDieListe()
    {
        var task = await SetUpAsync();
        using var service = Create();
        await service.SyncNowAsync(_sync.Token);

        await service.DiscardAsync(Assert.Single(await service.GetUnsyncedAsync(_sync.Token)), _sync.Token);

        Assert.Equal("Serverstand", await TitleAsync(task.Id));
        Assert.Empty(await service.GetUnsyncedAsync(_sync.Token));
        Assert.Equal(0, service.Status.Unsynced);
    }

    [Fact]
    public async Task DiscardAsync_NetzFehltUndAppNeustart_HoltServerstandImNaechstenLauf()
    {
        var task = await SetUpAsync();
        using (var first = Create())
        {
            await first.SyncNowAsync(_sync.Token);
            _pullFails = true;
            await first.DiscardAsync(Assert.Single(await first.GetUnsyncedAsync(_sync.Token)), _sync.Token);
            Assert.Equal("Milch", await TitleAsync(task.Id));
        }

        _pullFails = false;
        using var restarted = Create();
        await restarted.SyncNowAsync(_sync.Token);

        Assert.Equal("Serverstand", await TitleAsync(task.Id));
        Assert.Empty(await restarted.GetUnsyncedAsync(_sync.Token));
    }

    [Fact]
    public async Task SyncNowAsync_EndgueltigAbgelehnt_VerwirftAutomatischMitHinweis()
    {
        var task = await SetUpAsync();
        _reason = "purged";
        using var service = Create();
        var discarded = new List<SyncRejection>();
        service.Discarded += (_, rejections) => discarded.AddRange(rejections);

        await service.SyncNowAsync(_sync.Token);

        Assert.Equal("title", Assert.Single(discarded).Field);
        Assert.Equal("Serverstand", await TitleAsync(task.Id));
        Assert.Empty(await service.GetUnsyncedAsync(_sync.Token));
    }

    [Fact]
    public async Task SyncNowAsync_SpaeterBestaetigt_EntferntEintragAusDerListe()
    {
        var task = await SetUpAsync();
        using var service = Create();
        await service.SyncNowAsync(_sync.Token);
        _rejectTitle = false;
        await _sync.Tasks.SaveAsync(task.Rename("Brot", _sync.Clock.GetUtcNow()), _sync.Token);

        await service.SyncNowAsync(_sync.Token);

        Assert.Empty(await service.GetUnsyncedAsync(_sync.Token));
    }

    [Fact]
    public async Task ResetAsync_AbgelehnteAenderungInDerListe_BehaeltDenEintrag()
    {
        var task = await SetUpAsync();
        using var service = Create();
        await service.SyncNowAsync(_sync.Token);

        await _sync.Store.ResetAsync("server|anna", _sync.Token);

        Assert.Equal("Milch", await TitleAsync(task.Id));
    }
}
