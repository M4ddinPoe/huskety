using Huskety.App.Application;
using Huskety.App.Application.Import;
using Huskety.App.Infrastructure.Import;
using Huskety.App.Infrastructure.Sync;
using Huskety.App.Tests.Lists;
using Huskety.Contracts.Export;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Tests.Import;

/// <summary>US-702c: Regeln wie beim Server (US-702a): Eingang, fehlende Verweise, Papierkorb, Vormerken fuer den Abgleich.</summary>
public sealed class LocalImportRulesTests : IAsyncLifetime
{
    private static readonly Guid _inboxId = TodoList.InboxIdFor(LocalUser.Id);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly WriteGate _gate = new();
    private ListFixture? _fixture;

    private ListFixture Fixture => _fixture!;

    public async ValueTask InitializeAsync() => _fixture = await ListFixture.CreateAsync();

    public ValueTask DisposeAsync()
    {
        _fixture?.Dispose();
        _gate.Dispose();
        return ValueTask.CompletedTask;
    }

    private Task<ImportOutcome> ImportAsync(HusketyExport export) =>
        new LocalImportService(new LocalImportStore(Fixture.Connections), _gate, Fixture.Clock)
            .ImportAsync(ImportFiles.Complete(export), _ct);

    [Fact]
    public async Task ImportAsync_EingangDerDatei_LandetImEingangDesGeraets()
    {
        var fileInbox = Guid.CreateVersion7();
        var task = ImportFiles.Todo(Guid.CreateVersion7(), fileInbox);

        var outcome = await ImportAsync(ImportFiles.Export([], [ImportFiles.Inbox(fileInbox)], [task]));

        Assert.Equal(new ImportResponse(new(0, 0), new(0, 0), new(1, 0)), outcome.Counts);
        Assert.Equal(_inboxId, (await Fixture.Tasks.FindAsync(task.Id, _ct))!.ListId.Value);
        Assert.Null(await Fixture.Lists.FindAsync(fileInbox, _ct));
    }

    [Fact]
    public async Task ImportAsync_FehlenderOrdnerUndFehlendeListe_ListeOhneOrdnerAufgabeImEingang()
    {
        var list = ImportFiles.List(Guid.CreateVersion7(), folderId: Guid.CreateVersion7());
        var orphan = ImportFiles.Todo(Guid.CreateVersion7(), Guid.CreateVersion7());

        await ImportAsync(ImportFiles.Export([], [ImportFiles.Inbox(Guid.CreateVersion7()), list], [orphan]));

        Assert.Null((await Fixture.Lists.FindAsync(list.Id, _ct))!.FolderId.Value);
        Assert.Equal(_inboxId, (await Fixture.Tasks.FindAsync(orphan.Id, _ct))!.ListId.Value);
    }

    [Fact]
    public async Task ImportAsync_ListeImPapierkorb_WirdUebersprungenUndAufgabeKommtInDenEingang()
    {
        var now = Fixture.Clock.GetUtcNow();
        var deleted = TodoList.Create("Weg", 0, Fixture.Clock).MarkDeleted(now);
        await Fixture.Lists.SaveAsync(deleted, _ct);
        var task = ImportFiles.Todo(Guid.CreateVersion7(), deleted.Id);

        var outcome = await ImportAsync(ImportFiles.Export(
            [], [ImportFiles.Inbox(Guid.CreateVersion7()), ImportFiles.List(deleted.Id, name: "Neu")], [task]));

        Assert.Equal(new ImportCount(0, 1), outcome.Counts!.Lists);
        var kept = (await Fixture.Lists.FindAsync(deleted.Id, _ct))!;
        Assert.Equal(("Weg", true), (kept.Title.Value, kept.Deleted.Value));
        Assert.Equal(_inboxId, (await Fixture.Tasks.FindAsync(task.Id, _ct))!.ListId.Value);
    }

    [Fact]
    public async Task ImportAsync_VorhandeneAufgabe_WirdNichtUeberschrieben()
    {
        var existing = await Fixture.AddTaskAsync(_inboxId);

        var outcome = await ImportAsync(ImportFiles.Export(
            [], [ImportFiles.Inbox(Guid.CreateVersion7())], [ImportFiles.Todo(existing.Id, _inboxId, "Anders")]));

        Assert.Equal(new ImportCount(0, 1), outcome.Counts!.Tasks);
        Assert.Equal(existing, await Fixture.Tasks.FindAsync(existing.Id, _ct));
    }

    [Fact]
    public async Task ImportAsync_VorhandenerOrdner_ListeKommtTrotzdemHinein()
    {
        var folder = Folder.Create("Arbeit", 0, Fixture.Clock);
        await Fixture.FolderRepository.SaveAsync(folder, _ct);
        var list = ImportFiles.List(Guid.CreateVersion7(), folder.Id);

        await ImportAsync(ImportFiles.Export([ImportFiles.Folder(folder.Id, "Anders")], [ImportFiles.Inbox(Guid.CreateVersion7()), list], []));

        Assert.Equal(folder.Id, (await Fixture.Lists.FindAsync(list.Id, _ct))!.FolderId.Value);
        Assert.Equal("Arbeit", (await Fixture.FolderRepository.FindAsync(folder.Id, _ct))!.Title.Value);
    }

    [Fact]
    public async Task ImportAsync_FehlerMittenImSchreiben_SpeichertNichts()
    {
        var folder = ImportFiles.Folder(Guid.CreateVersion7());
        var broken = ImportFiles.Todo(Guid.CreateVersion7(), _inboxId, dueDate: "kaputt");
        var plan = new LocalImportPlan([folder], [], [broken], new ImportResponse(new(1, 0), new(0, 0), new(1, 0)));
        var store = new LocalImportStore(Fixture.Connections);

        await Assert.ThrowsAsync<FormatException>(
            () => store.ImportAsync([folder.Id, broken.Id], _ => plan, Fixture.Clock.GetUtcNow(), _ct));

        Assert.Null(await Fixture.FolderRepository.FindAsync(folder.Id, _ct));
        Assert.Null(await Fixture.Tasks.FindAsync(broken.Id, _ct));
    }

    [Fact]
    public async Task ImportAsync_IdMitValidationAblehnung_WirdAngelegt()
    {
        var id = Guid.CreateVersion7();
        await using (var connection = await Fixture.Connections.OpenAsync(_ct))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO sync_rejected (Kind, EntityId, Field, Reason) VALUES ('task', @Id, 'title', 'validation')";
            command.Parameters.AddWithValue("@Id", id.ToString());
            await command.ExecuteNonQueryAsync(_ct);
        }

        var outcome = await ImportAsync(ImportFiles.Export(
            [], [ImportFiles.Inbox(Guid.CreateVersion7())], [ImportFiles.Todo(id, _inboxId)]));

        Assert.Equal(new ImportCount(1, 0), outcome.Counts!.Tasks);
        Assert.NotNull(await Fixture.Tasks.FindAsync(id, _ct));
    }

    [Fact]
    public async Task ImportAsync_IdNurNochInAbgelehntenAenderungen_WirdUebersprungen()
    {
        var id = Guid.CreateVersion7();
        await using (var connection = await Fixture.Connections.OpenAsync(_ct))
        {
            await using var command = connection.CreateCommand();
            command.CommandText = "INSERT INTO sync_rejected (Kind, EntityId, Field, Reason) VALUES ('task', @Id, 'purged', 'purged')";
            command.Parameters.AddWithValue("@Id", id.ToString());
            await command.ExecuteNonQueryAsync(_ct);
        }

        var outcome = await ImportAsync(ImportFiles.Export(
            [], [ImportFiles.Inbox(Guid.CreateVersion7())], [ImportFiles.Todo(id, _inboxId)]));

        Assert.Equal(new ImportCount(0, 1), outcome.Counts!.Tasks);
        Assert.Null(await Fixture.Tasks.FindAsync(id, _ct));
    }

    [Fact]
    public async Task ImportAsync_NachDemLesen_HaeltDieSchreibsperre()
    {
        var folder = ImportFiles.Folder(Guid.CreateVersion7());
        var plan = new LocalImportPlan([folder], [], [], new ImportResponse(new(1, 0), new(0, 0), new(0, 0)));
        var blocked = false;
        LocalImportPlan Probe(LocalImportTargets targets)
        {
            using var other = Fixture.Connections.OpenAsync(_ct).GetAwaiter().GetResult();
            using var command = other.CreateCommand();
            command.CommandText = "PRAGMA busy_timeout = 0";
            command.ExecuteNonQuery();
            command.CommandTimeout = 1;
            command.CommandText = "BEGIN IMMEDIATE";
            var watch = System.Diagnostics.Stopwatch.StartNew();
            blocked = Assert.Throws<SqliteException>(() => command.ExecuteNonQuery()).SqliteErrorCode == 5;
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), watch.Elapsed.ToString());
            return plan;
        }

        await new LocalImportStore(Fixture.Connections).ImportAsync([folder.Id], Probe, Fixture.Clock.GetUtcNow(), _ct);

        Assert.True(blocked);
    }

    [Fact]
    public async Task ImportAsync_LokalerModus_MerktAlleFelderFuerDenAbgleichVor()
    {
        var store = new SqliteSyncStore(Fixture.Connections);
        var before = await store.CountPendingAsync(_ct);

        await ImportAsync(ImportFiles.Export(
            [ImportFiles.Folder(Guid.CreateVersion7())],
            [ImportFiles.Inbox(Guid.CreateVersion7()), ImportFiles.List(Guid.CreateVersion7())],
            [ImportFiles.Todo(Guid.CreateVersion7(), Guid.CreateVersion7())]));

        var pending = await store.CountPendingAsync(_ct) - before;
        var fields = SyncField.All.Count;
        Assert.Equal(fields, pending);
    }
}
