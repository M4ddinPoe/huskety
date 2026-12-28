using Huskety.App.Application.Abstractions;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Sync;

public sealed class SyncPullTests : IDisposable
{
    private static readonly Guid _low = new("00000000-0000-7000-8000-000000000001");
    private static readonly Guid _high = new("ffffffff-0000-7000-8000-000000000001");
    private static readonly IReadOnlySet<FieldRef> _none = new HashSet<FieldRef>();

    private readonly SyncFixture _sync = new();

    public void Dispose() => _sync.Dispose();

    private Task<bool> ApplyAsync(Guid own, IReadOnlyList<PulledChange> changes, IReadOnlySet<FieldRef>? forced = null) =>
        _sync.Store.ApplyPullAsync("server|anna", changes, 7, own, forced ?? _none, _sync.Token);

    [Fact]
    public async Task ApplyPullAsync_UnbekannteAufgabe_LegtSieAnUndSendetSieNichtZurueck()
    {
        var id = Guid.CreateVersion7();
        var at = _sync.Clock.GetUtcNow();

        await ApplyAsync(_low, [SyncFixture.Pulled("task", id, "title", "Milch", at, _high), SyncFixture.Pulled("task", id, "listId", null, at, _high)]);

        var task = await _sync.Tasks.FindAsync(id, _sync.Token);
        Assert.Equal("Milch", task!.Title.Value);
        Assert.Equal(TodoList.InboxIdFor(LocalUser.Id), task.ListId.Value);
        Assert.Equal(_high, task.Title.DeviceId);
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
        Assert.Equal(7, (await _sync.Store.GetCheckpointAsync("server|anna", _sync.Token)).Cursor);
    }

    [Fact]
    public async Task ApplyPullAsync_NeuereLokaleAenderung_BleibtErhalten()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "Lokal", 0, _sync.Clock);
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        var older = task.Title.UpdatedAt.AddMinutes(-5);

        await ApplyAsync(_low, [SyncFixture.Pulled("task", task.Id, "title", "Server", older, _high)]);

        Assert.Equal("Lokal", (await _sync.Tasks.FindAsync(task.Id, _sync.Token))!.Title.Value);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ApplyPullAsync_GleichstandMitPlatzhalter_ErgibtDasselbeWieMitEchterId(bool pulledIsLarger)
    {
        var own = pulledIsLarger ? _low : _high;
        var pulled = pulledIsLarger ? _high : _low;
        var withPlaceholder = await WinnerAsync(own, pulled, Guid.Empty);
        using var second = new SyncFixture();

        var withRealId = await WinnerAsync(own, pulled, own, second);

        Assert.Equal(withRealId, withPlaceholder);
        Assert.Equal(pulledIsLarger ? "Server" : "Lokal", withPlaceholder);
    }

    private async Task<string> WinnerAsync(Guid own, Guid pulled, Guid stored, SyncFixture? other = null)
    {
        var fixture = other ?? _sync;
        var task = TodoTask.Create(Guid.NewGuid(), "Lokal", 0, fixture.Clock) with { Title = new("Lokal", fixture.Clock.GetUtcNow(), stored) };
        await fixture.Tasks.SaveAsync(task, fixture.Token);

        await fixture.Store.ApplyPullAsync(
            "k", [SyncFixture.Pulled("task", task.Id, "title", "Server", task.Title.UpdatedAt, pulled)], null, own, _none, fixture.Token);

        return (await fixture.Tasks.FindAsync(task.Id, fixture.Token))!.Title.Value;
    }

    [Fact]
    public async Task ApplyPullAsync_AbgeholterWert_SpeichertNieDenPlatzhalter()
    {
        var id = Guid.CreateVersion7();

        await ApplyAsync(_low, [SyncFixture.Pulled("task", id, "title", "Milch", _sync.Clock.GetUtcNow(), _high)]);

        Assert.NotEqual(Guid.Empty, (await _sync.Tasks.FindAsync(id, _sync.Token))!.Title.DeviceId);
    }

    [Fact]
    public async Task ApplyPullAsync_UnbekannterFarbschluessel_WirdBehaltenUndWiederGesendet()
    {
        var id = Guid.CreateVersion7();
        var at = _sync.Clock.GetUtcNow();

        await ApplyAsync(_low, [SyncFixture.Pulled("list", id, "color", "neon", at, _high)]);
        await _sync.Store.ClearAsync(_sync.Token);

        Assert.Equal("neon", (await _sync.Lists.FindAsync(id, _sync.Token))!.Color.Value);
        var batch = await _sync.Store.PrepareBatchAsync(500, _sync.Token);
        Assert.Equal("neon", Assert.Single(batch, change => change.Field == "color").Value.GetString());
    }

    [Fact]
    public async Task ApplyPullAsync_Purged_LeertDenInhaltUndBehaeltDieMarkierung()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "Geheim", 0, _sync.Clock).MarkDeleted(_sync.Clock.GetUtcNow());
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        var at = _sync.Clock.GetUtcNow().AddMinutes(1);

        await ApplyAsync(_low, [SyncFixture.Pulled("task", task.Id, "purged", true, at, _high)]);

        Assert.True((await _sync.Tasks.FindAsync(task.Id, _sync.Token))!.IsPurged);
    }

    [Fact]
    public async Task ApplyPullAsync_ErzwungenesFeld_UebernimmtDenServerstandTrotzNeuererLokalerAenderung()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "Lokal", 0, _sync.Clock);
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        var forced = new HashSet<FieldRef> { new("task", task.Id, "title") };

        await ApplyAsync(_low, [SyncFixture.Pulled("task", task.Id, "title", "Server", task.Title.UpdatedAt.AddMinutes(-5), _high)], forced);

        Assert.Equal("Server", (await _sync.Tasks.FindAsync(task.Id, _sync.Token))!.Title.Value);
    }

    [Fact]
    public async Task ResetAsync_VerwirftBestandAberBehaeltAusstehendes()
    {
        var sent = TodoTask.Create(Guid.NewGuid(), "Gesendet", 0, _sync.Clock);
        await _sync.Tasks.SaveAsync(sent, _sync.Token);
        await _sync.DrainAsync();
        var unsent = TodoTask.Create(Guid.NewGuid(), "Nur lokal", 1, _sync.Clock);
        await _sync.Tasks.SaveAsync(unsent, _sync.Token);
        await _sync.Store.ApplyPullAsync("k", [], 99, _low, _none, _sync.Token);

        await _sync.Store.ResetAsync("k", _sync.Token);

        Assert.Null(await _sync.Tasks.FindAsync(sent.Id, _sync.Token));
        Assert.NotNull(await _sync.Tasks.FindAsync(unsent.Id, _sync.Token));
        Assert.Equal(0, (await _sync.Store.GetCheckpointAsync("k", _sync.Token)).Cursor);
        Assert.Equal(9, await _sync.Store.CountPendingAsync(_sync.Token));
    }
}
