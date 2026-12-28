using Huskety.App.Application.Abstractions;
using Huskety.App.Infrastructure.Sync;
using Huskety.App.Tests.Sync;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Notes;

/// <summary>Das nur lesbare Sync-Feld <c>noteVersionCount</c> (US-407): lokal gespeichert, nie gesendet, legt nichts an.</summary>
public sealed class NoteVersionCountPullTests : IDisposable
{
    private static readonly Guid _own = new("00000000-0000-7000-8000-000000000001");
    private static readonly Guid _server = new("ffffffff-0000-7000-8000-000000000001");

    private readonly SyncFixture _sync = new();

    public void Dispose() => _sync.Dispose();

    private SqliteNoteVersionCounts Counts => new(_sync.Connections);

    private Task<bool> ApplyAsync(params PulledChange[] changes) =>
        _sync.Store.ApplyPullAsync("server|anna", changes, 3, _own, new HashSet<FieldRef>(), _sync.Token);

    private static PulledChange Count(Guid id, long value, DateTimeOffset at) =>
        SyncFixture.Pulled(SyncKinds.Task, id, SqliteSyncStore.NoteVersionCountField, value, at, _server);

    [Fact]
    public async Task ApplyPullAsync_NoteVersionCount_WirdGespeichertUndNieGesendet()
    {
        var task = TodoTask.Create(Guid.NewGuid(), "Aufgabe", 0, _sync.Clock);
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        await _sync.DrainAsync();

        await ApplyAsync(Count(task.Id, 2, _sync.Clock.GetUtcNow()));

        Assert.Equal(2, await Counts.GetAsync(task.Id, _sync.Token));
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
    }

    [Fact]
    public async Task ApplyPullAsync_NurNoteVersionCountFuerUnbekannteAufgabe_LegtKeineAufgabeAn()
    {
        var id = Guid.CreateVersion7();

        await ApplyAsync(Count(id, 1, _sync.Clock.GetUtcNow()));

        Assert.Null(await _sync.Tasks.FindAsync(id, _sync.Token));
        Assert.Equal(1, await Counts.GetAsync(id, _sync.Token));
    }

    [Fact]
    public async Task ApplyPullAsync_AeltererZaehler_UeberschreibtNeuerenNicht()
    {
        var id = Guid.CreateVersion7();
        var now = _sync.Clock.GetUtcNow();

        await ApplyAsync(Count(id, 3, now));
        await ApplyAsync(Count(id, 1, now.AddMinutes(-1)));

        Assert.Equal(3, await Counts.GetAsync(id, _sync.Token));
    }

    [Fact]
    public async Task ApplyPullAsync_NeuererZaehler_ErsetztAlten()
    {
        var id = Guid.CreateVersion7();
        var now = _sync.Clock.GetUtcNow();

        await ApplyAsync(Count(id, 3, now));
        await ApplyAsync(Count(id, 0, now.AddMinutes(1)));

        Assert.Equal(0, await Counts.GetAsync(id, _sync.Token));
    }

    [Fact]
    public async Task ResetAsync_VollstaendigerStand_VergisstZaehler()
    {
        var id = Guid.CreateVersion7();
        await ApplyAsync(Count(id, 2, _sync.Clock.GetUtcNow()));

        await _sync.Store.ResetAsync("server|anna", _sync.Token);

        Assert.Equal(0, await Counts.GetAsync(id, _sync.Token));
    }

    [Fact]
    public async Task GetAsync_OhneEintrag_IstNull() =>
        Assert.Equal(0, await Counts.GetAsync(Guid.CreateVersion7(), _sync.Token));
}
