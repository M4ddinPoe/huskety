using System.Text.Json;
using Huskety.App.Application.Account;
using Huskety.App.Application.Export;
using Huskety.App.Infrastructure.Export;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.Contracts.Export;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Export;

/// <summary>US-701b: Im lokalen Modus entsteht der Export aus SQLite, im Format aus US-701a.</summary>
public sealed class LocalExportTests : IAsyncLifetime
{
    private static readonly Guid _inboxId = TodoList.InboxIdFor(LocalUser.Id);

    /// <summary>Der Eingang im Export: eine UUIDv7, damit Server und App den Export wieder einlesen (US-702a, US-702c).</summary>
    private static readonly Guid _exportInboxId = LocalExportMapper.ExportInboxId(_inboxId);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeAccount _account = new();
    private ListFixture? _fixture;

    private ListFixture Fixture => _fixture!;

    public async ValueTask InitializeAsync()
    {
        _fixture = await ListFixture.CreateAsync();
        _account.Change(AccountState.LocalOnly);
    }

    public ValueTask DisposeAsync()
    {
        _fixture?.Dispose();
        return ValueTask.CompletedTask;
    }

    private ExportService CreateService() =>
        new(_account, new FakeSyncCredentials(), new FakeExportApi(), new LocalExportSource(Fixture.Connections), Fixture.Clock);

    private static HusketyExport Parse(byte[] content) =>
        JsonSerializer.Deserialize<HusketyExport>(content, JsonSerializerOptions.Web)!;

    [Fact]
    public async Task PrepareAsync_LeereDatenbank_BestehtSchemaMitEingang()
    {
        var outcome = await CreateService().PrepareAsync(_ct);

        Assert.Equal(ExportStatus.Ready, outcome.Status);
        Assert.Equal("huskety-export-2026-03-01.json", outcome.FileName);
        ExportSchema.AssertValid(outcome.Content);
        var inbox = Assert.Single(Parse(outcome.Content).Lists);
        Assert.Equal((_exportInboxId, true, 7), (inbox.Id, inbox.IsInbox, inbox.Id.Version));
    }

    [Fact]
    public async Task PrepareAsync_Eingang_HatInJedemExportDieselbeKennung()
    {
        await Fixture.Lists.SaveAsync(TodoList.CreateInbox(LocalUser.Id, Fixture.Clock), _ct);

        var first = Parse((await CreateService().PrepareAsync(_ct)).Content);
        Fixture.Clock.Advance(TimeSpan.FromDays(1));
        var second = Parse((await CreateService().PrepareAsync(_ct)).Content);

        Assert.Equal(_exportInboxId, Assert.Single(first.Lists).Id);
        Assert.Equal(_exportInboxId, Assert.Single(second.Lists).Id);
    }

    [Fact]
    public async Task PrepareAsync_VolleDaten_BestehtSchemaUndUebernimmtFelder()
    {
        var now = Fixture.Clock.GetUtcNow();
        var folder = Folder.Create("Privat", 1, Fixture.Clock);
        var list = TodoList.Create("Einkauf", 2, "#2E9E6A", "ShoppingCart", Fixture.Clock).MoveToFolder(folder.Id, now).SetSort(TaskSort.ByDate, now);
        var task = TodoTask.Create(list.Id, "Milch", 3, Fixture.Clock)
            .SetDue(new DateOnly(2026, 12, 24), new TimeOnly(9, 0), now)
            .SetReminder(new DateTime(2026, 12, 24, 8, 30, 0), now)
            .SetNote("Bio", now);
        var done = TodoTask.Create(_inboxId, "Erledigt", 0, Fixture.Clock).SetCompleted(true, now.AddMinutes(5));
        await Fixture.FolderRepository.SaveAsync(folder, _ct);
        await Fixture.Lists.SaveAsync(list, _ct);
        await Fixture.Tasks.SaveAllAsync([task, done], _ct);

        var outcome = await CreateService().PrepareAsync(_ct);

        ExportSchema.AssertValid(outcome.Content);
        var export = Parse(outcome.Content);
        Assert.Equal(("Privat", 1L), (Assert.Single(export.Folders).Name, export.Folders[0].SortOrder));
        var exported = Assert.Single(export.Lists, item => !item.IsInbox);
        Assert.Equal((folder.Id, "green", "shopping-cart", "due"), (exported.FolderId, exported.Color, exported.Icon, exported.SortMode));
        var milk = Assert.Single(export.Tasks, item => item.Title == "Milch");
        Assert.Equal((list.Id, "Bio", "2026-12-24", "09:00", "2026-12-24T08:30"), (milk.ListId, milk.Note, milk.DueDate, milk.DueTime, milk.ReminderAt));
        Assert.Null(milk.CompletedAt);
        var finished = Assert.Single(export.Tasks, item => item.Title == "Erledigt");
        Assert.Equal((_exportInboxId, true, now.AddMinutes(5).UtcDateTime), (finished.ListId, finished.Completed, finished.CompletedAt));
    }

    [Fact]
    public async Task PrepareAsync_Papierkorb_FehltUndVerweiseBleibenGueltig()
    {
        var now = Fixture.Clock.GetUtcNow();
        var deletedFolder = Folder.Create("Alt", 0, Fixture.Clock).MarkDeleted(now);
        var inDeletedFolder = TodoList.Create("Ohne Ordner", 0, Fixture.Clock).MoveToFolder(deletedFolder.Id, now);
        var deletedList = TodoList.Create("Weg", 1, Fixture.Clock).MarkDeleted(now);
        var orphan = TodoTask.Create(Guid.CreateVersion7(), "Liste fehlt", 0, Fixture.Clock);
        await Fixture.FolderRepository.SaveAsync(deletedFolder, _ct);
        await Fixture.Lists.SaveAllAsync([inDeletedFolder, deletedList], _ct);
        await Fixture.Tasks.SaveAllAsync(
            [
                TodoTask.Create(deletedList.Id, "In geloeschter Liste", 0, Fixture.Clock),
                TodoTask.Create(_inboxId, "Geloescht", 0, Fixture.Clock).MarkDeleted(now),
                orphan,
            ],
            _ct);

        var outcome = await CreateService().PrepareAsync(_ct);

        ExportSchema.AssertValid(outcome.Content);
        var export = Parse(outcome.Content);
        Assert.Empty(export.Folders);
        Assert.DoesNotContain(export.Lists, item => item.Id == deletedList.Id);
        Assert.Null(Assert.Single(export.Lists, item => item.Id == inDeletedFolder.Id).FolderId);
        var task = Assert.Single(export.Tasks);
        Assert.Equal((orphan.Id, _exportInboxId), (task.Id, task.ListId));
    }
}
