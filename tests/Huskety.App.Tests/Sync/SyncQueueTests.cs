using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Sync;

public sealed class SyncQueueTests : IDisposable
{
    private readonly SyncFixture _sync = new();

    public void Dispose() => _sync.Dispose();

    private TodoTask NewTask(string title = "Milch") => TodoTask.Create(TodoList.InboxIdFor(LocalUser.Id), title, 1, _sync.Clock);

    [Fact]
    public async Task SaveAsync_NeueAufgabe_MerktAlleAbgleichbarenFelderVor()
    {
        await _sync.Tasks.SaveAsync(NewTask(), _sync.Token);

        Assert.Equal(9, await _sync.Store.CountPendingAsync(_sync.Token));
    }

    [Fact]
    public async Task SaveAsync_UnveraendertGespeichert_MerktNichtsNeuVor()
    {
        var task = NewTask();
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        await _sync.DrainAsync();

        await _sync.Tasks.SaveAsync(task, _sync.Token);

        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
    }

    [Fact]
    public async Task SaveAsync_NurTitelGeaendert_MerktNurDiesesFeldVor()
    {
        var task = NewTask();
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        await _sync.DrainAsync();

        _sync.Clock.Advance(TimeSpan.FromMinutes(1));
        await _sync.Tasks.SaveAsync(task.Rename("Brot", _sync.Clock.GetUtcNow()), _sync.Token);

        var batch = await _sync.Store.PrepareBatchAsync(500, _sync.Token);
        var change = Assert.Single(batch);
        Assert.Equal("title", change.Field);
        Assert.Equal("Brot", change.Value.GetString());
    }

    [Fact]
    public async Task PrepareBatchAsync_FeldNachAbbruchGeaendert_TraegtNeueChangeIdFuerDenNeuenWert()
    {
        var task = NewTask();
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        await _sync.DrainAsync();
        await _sync.Tasks.SaveAsync(task.Rename("Brot", _sync.Clock.GetUtcNow()), _sync.Token);
        var first = Assert.Single(await _sync.Store.PrepareBatchAsync(500, _sync.Token));

        // Abbruch nach dem Senden, danach aendert der Nutzer dasselbe Feld.
        _sync.Clock.Advance(TimeSpan.FromMinutes(1));
        await _sync.Tasks.SaveAsync(task.Rename("Butter", _sync.Clock.GetUtcNow()), _sync.Token);
        var second = Assert.Single(await _sync.Store.PrepareBatchAsync(500, _sync.Token));

        Assert.NotEqual(first.ChangeId, second.ChangeId);
        Assert.Equal("Butter", second.Value.GetString());
    }

    [Fact]
    public async Task PrepareBatchAsync_WiederholungNachAbbruch_TraegtDieselbeChangeId()
    {
        await _sync.Tasks.SaveAsync(NewTask(), _sync.Token);
        var first = await _sync.Store.PrepareBatchAsync(500, _sync.Token);

        // Abbruch nach dem Senden und vor der Bestaetigung: nichts wird bestaetigt.
        var second = await _sync.Store.PrepareBatchAsync(500, _sync.Token);

        Assert.Equal(first.Select(change => change.ChangeId), second.Select(change => change.ChangeId));
        Assert.Equal(9, second.Count);
    }

    [Fact]
    public async Task AcknowledgeAsync_FeldInzwischenGeaendert_BleibtVorgemerkt()
    {
        var task = NewTask();
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        var sent = await _sync.Store.PrepareBatchAsync(500, _sync.Token);
        _sync.Clock.Advance(TimeSpan.FromMinutes(1));
        await _sync.Tasks.SaveAsync(task.Rename("Brot", _sync.Clock.GetUtcNow()), _sync.Token);

        await _sync.Store.AcknowledgeAsync(sent.Select(change => new ChangeResult(change.ChangeId, SyncKinds.Accepted, null)).ToList(), _sync.Token);

        var rest = await _sync.Store.PrepareBatchAsync(500, _sync.Token);
        Assert.Equal("Brot", Assert.Single(rest).Value.GetString());
    }

    [Fact]
    public async Task AcknowledgeAsync_ServerHatZeitstempelBegrenzt_UebernimmtWertLokalOhneNeuesVormerken()
    {
        var task = NewTask();
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        var sent = await _sync.Store.PrepareBatchAsync(500, _sync.Token);
        var capped = _sync.Clock.GetUtcNow().AddDays(-2);
        var results = sent.Select(change => new ChangeResult(
            change.ChangeId, SyncKinds.Accepted, null, change.Field == "title" ? capped : null)).ToList();

        await _sync.Store.AcknowledgeAsync(results, _sync.Token);

        var stored = await _sync.Tasks.FindAsync(task.Id, _sync.Token);
        Assert.Equal(capped, stored!.Title.UpdatedAt);
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
    }

    [Fact]
    public async Task AcknowledgeAsync_Abgelehnt_LiefertAblehnungMerktSieDauerhaftUndLeertDieWarteschlange()
    {
        await _sync.Tasks.SaveAsync(NewTask(), _sync.Token);
        var sent = await _sync.Store.PrepareBatchAsync(500, _sync.Token);
        var results = sent.Select(change => new ChangeResult(change.ChangeId, SyncKinds.Rejected, "invalidValue")).ToList();

        var rejections = await _sync.Store.AcknowledgeAsync(results, _sync.Token);

        Assert.Equal(9, rejections.Count);
        Assert.All(rejections, rejection => Assert.Equal("invalidValue", rejection.Reason));
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
        Assert.Equal(9, (await _sync.Store.GetRejectedAsync(_sync.Token)).Count);
    }

    [Fact]
    public async Task PrepareBatchAsync_Eingang_WirdNieAlsListeGesendet()
    {
        await _sync.Lists.SaveAsync(TodoList.CreateInbox(LocalUser.Id, _sync.Clock), _sync.Token);

        var batch = await _sync.Store.PrepareBatchAsync(500, _sync.Token);

        Assert.Empty(batch);
        Assert.Equal(0, await _sync.Store.CountPendingAsync(_sync.Token));
    }

    [Fact]
    public async Task PrepareBatchAsync_AufgabeImEingang_SendetListIdAlsNull()
    {
        await _sync.Tasks.SaveAsync(NewTask(), _sync.Token);

        var batch = await _sync.Store.PrepareBatchAsync(500, _sync.Token);

        var list = Assert.Single(batch, change => change.Field == "listId");
        Assert.Equal(System.Text.Json.JsonValueKind.Null, list.Value.ValueKind);
    }

    [Fact]
    public async Task PrepareBatchAsync_OrdnerListeAufgabe_SendetVerweiseZuerst()
    {
        var folder = Folder.Create("Haus", 0, _sync.Clock);
        var list = TodoList.Create("Einkauf", 0, _sync.Clock).MoveToFolder(folder.Id, _sync.Clock.GetUtcNow());
        await _sync.Tasks.SaveAsync(TodoTask.Create(list.Id, "Milch", 0, _sync.Clock), _sync.Token);
        await _sync.Lists.SaveAsync(list, _sync.Token);
        await _sync.Folders.SaveAsync(folder, _sync.Token);

        var kinds = (await _sync.Store.PrepareBatchAsync(500, _sync.Token)).Select(change => change.Kind).Distinct().ToList();

        Assert.Equal([SyncKinds.Folder, SyncKinds.List, SyncKinds.Task], kinds);
    }

    [Fact]
    public async Task PrepareBatchAsync_EndgueltigGeloeschteAufgabe_SendetLoeschenUndPurgedOhneInhalt()
    {
        var task = NewTask("Geheim").MarkDeleted(_sync.Clock.GetUtcNow());
        await _sync.Tasks.SaveAsync(task, _sync.Token);
        await _sync.DrainAsync();
        _sync.Clock.Advance(TimeSpan.FromMinutes(1));
        await _sync.Tasks.SaveAsync(task.Purge(_sync.Clock.GetUtcNow()), _sync.Token);

        var batch = await _sync.Store.PrepareBatchAsync(500, _sync.Token);

        Assert.Equal(["purged"], batch.Select(change => change.Field));
        Assert.DoesNotContain("Geheim", batch.Single().Value.ToString());
    }

    [Fact]
    public async Task PrepareBatchAsync_AlterWertOhneZeitstempel_SendetGueltigenZeitstempel()
    {
        await _sync.Lists.SaveAsync(TodoList.Create("Einkauf", 0, _sync.Clock) with { Color = new("#2E9E6A", default) }, _sync.Token);

        var batch = await _sync.Store.PrepareBatchAsync(500, _sync.Token);

        Assert.All(batch, change => Assert.True(change.ChangedAt >= DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public async Task SaveWithTasksAsync_ListeGeloescht_SendetLoeschenFuerListeUndJedeAufgabeMitGleichemZeitstempel()
    {
        var list = TodoList.Create("Einkauf", 0, _sync.Clock);
        var tasks = new[] { TodoTask.Create(list.Id, "Milch", 0, _sync.Clock), TodoTask.Create(list.Id, "Brot", 1, _sync.Clock) };
        await _sync.Lists.SaveWithTasksAsync(list, tasks, _sync.Token);
        await _sync.DrainAsync();
        _sync.Clock.Advance(TimeSpan.FromMinutes(1));
        var now = _sync.Clock.GetUtcNow();

        await _sync.Lists.SaveWithTasksAsync(list.MarkDeleted(now), tasks.Select(task => task.MarkDeleted(now)).ToList(), _sync.Token);

        var batch = await _sync.Store.PrepareBatchAsync(500, _sync.Token);
        Assert.Equal(3, batch.Count);
        Assert.All(batch, change => Assert.Equal("deleted", change.Field));
        Assert.All(batch, change => Assert.Equal(now, change.ChangedAt));
    }

    [Fact]
    public async Task ClearAsync_MerktAlleDatenFuerDasNaechsteKontoVor()
    {
        await _sync.Tasks.SaveAsync(NewTask(), _sync.Token);
        await _sync.DrainAsync();

        await _sync.Store.ClearAsync(_sync.Token);

        Assert.Equal(9, await _sync.Store.CountPendingAsync(_sync.Token));
    }
}
