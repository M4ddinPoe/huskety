using System.Text;
using System.Text.Json;
using Huskety.App.Application;
using Huskety.App.Application.Account;
using Huskety.App.Application.Export;
using Huskety.App.Application.Import;
using Huskety.App.Infrastructure.Export;
using Huskety.App.Infrastructure.Import;
using Huskety.App.Tests.Export;
using Huskety.App.Tests.Lists;
using Huskety.App.Tests.Sync;
using Huskety.Contracts.Export;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Import;

/// <summary>US-702c: Import im lokalen Modus gegen echtes SQLite: Rundreise, zweiter Import, kaputte Dateien.</summary>
public sealed class LocalImportTests : IAsyncLifetime
{
    private static readonly Guid _inboxId = TodoList.InboxIdFor(LocalUser.Id);
    private readonly CancellationToken _ct = TestContext.Current.CancellationToken;
    private readonly FakeAccount _account = new();
    private readonly WriteGate _gate = new();
    private ListFixture? _source;
    private ListFixture? _target;

    private ListFixture Source => _source!;

    private ListFixture Target => _target!;

    public async ValueTask InitializeAsync()
    {
        _source = await ListFixture.CreateAsync();
        _target = await ListFixture.CreateAsync();
        _account.Change(AccountState.LocalOnly);
    }

    public ValueTask DisposeAsync()
    {
        _source?.Dispose();
        _target?.Dispose();
        _gate.Dispose();
        return ValueTask.CompletedTask;
    }

    private LocalImportService Importer(ListFixture fixture) => new(new LocalImportStore(fixture.Connections), _gate, fixture.Clock);

    private async Task<byte[]> ExportAsync(ListFixture fixture) =>
        (await new ExportService(_account, new FakeSyncCredentials(), new FakeExportApi(), new LocalExportSource(fixture.Connections), fixture.Clock)
            .PrepareAsync(_ct)).Content;

    /// <summary>Was nach einem Import gleich sein muss: alles ausser den Zeitpunkten (die setzt der Import neu).</summary>
    private static HusketyExport Content(byte[] file)
    {
        var export = JsonSerializer.Deserialize<HusketyExport>(file, JsonSerializerOptions.Web)!;
        var at = DateTime.UnixEpoch;
        return export with
        {
            ExportedAt = at,
            Folders = [.. export.Folders.Select(folder => folder with { CreatedAt = at, UpdatedAt = at })],
            Lists = [.. export.Lists.Select(list => list with { CreatedAt = at, UpdatedAt = at })],
            Tasks = [.. export.Tasks.OrderBy(task => task.Id).Select(task => task with { CreatedAt = at, UpdatedAt = at, CompletedAt = null })],
        };
    }

    private async Task FillSourceAsync()
    {
        var clock = Source.Clock;
        var now = clock.GetUtcNow();
        var folder = Folder.Create("Privat", 1, clock);
        var list = TodoList.Create("Einkauf", 2, "#2E9E6A", "ShoppingCart", clock).MoveToFolder(folder.Id, now).SetSort(TaskSort.ByDate, now);
        var milk = TodoTask.Create(list.Id, "Milch", 3, clock)
            .SetDue(new DateOnly(2026, 12, 24), new TimeOnly(9, 0), now)
            .SetReminder(new DateTime(2026, 12, 24, 8, 30, 0), now)
            .SetNote("Bio", now);
        var done = TodoTask.Create(_inboxId, "Erledigt", 0, clock).SetCompleted(true, now);
        await Source.FolderRepository.SaveAsync(folder, _ct);
        await Source.Lists.SaveAsync(list, _ct);
        await Source.Tasks.SaveAllAsync([milk, done], _ct);
    }

    [Fact]
    public async Task ImportAsync_RundreiseLokalerExport_ErgibtDenselbenBestand()
    {
        await FillSourceAsync();
        var file = await ExportAsync(Source);

        var outcome = await Importer(Target).ImportAsync(file, _ct);

        Assert.Equal(ImportStatus.Ok, outcome.Status);
        Assert.Equal(new ImportResponse(new(1, 0), new(1, 0), new(2, 0)), outcome.Counts);
        var again = await ExportAsync(Target);
        ExportSchema.AssertValid(again);
        Assert.Equivalent(Content(file), Content(again), strict: true);
    }

    [Fact]
    public async Task ImportAsync_ZweiterImport_UeberspringtAllesUndAendertNichts()
    {
        await FillSourceAsync();
        var file = await ExportAsync(Source);
        await Importer(Target).ImportAsync(file, _ct);
        Target.Clock.Advance(TimeSpan.FromMinutes(5));
        var before = await ExportAsync(Target);

        var outcome = await Importer(Target).ImportAsync(file, _ct);

        Assert.Equal(new ImportResponse(new(0, 1), new(0, 1), new(0, 2)), outcome.Counts);
        Assert.Equal(before, await ExportAsync(Target));
    }

    [Fact]
    public async Task ImportAsync_InsEigeneGeraet_UeberspringtAlles()
    {
        await FillSourceAsync();

        var outcome = await Importer(Source).ImportAsync(await ExportAsync(Source), _ct);

        Assert.Equal(new ImportResponse(new(0, 1), new(0, 1), new(0, 2)), outcome.Counts);
    }

    public static TheoryData<string> BrokenFiles() =>
    [
        "kein json",
        """{"format":"huskety-export","formatVersion":1,"folders":[],"lists":[],"tasks":[]}""",
        """{"format":"anderes","formatVersion":1,"folders":[],"lists":[],"tasks":[]}""",
        """{"format":"huskety-export","formatVersion":1,"folders":[null],"lists":[],"tasks":[]}""",
        """{"format":"huskety-export","formatVersion":1,"folders":null,"lists":[],"tasks":[]}""",
    ];

    [Theory]
    [MemberData(nameof(BrokenFiles))]
    public async Task ImportAsync_KaputteDatei_SpeichertNichts(string content)
    {
        var outcome = await Importer(Target).ImportAsync(Encoding.UTF8.GetBytes(content), _ct);

        Assert.Equal((ImportStatus.Invalid, null), (outcome.Status, outcome.Counts));
        Assert.Empty(await Target.Tasks.ListAsync(_ct));
    }

    public static TheoryData<string> BrokenFields() => ["dueDate", "duplicate", "uuid4", "variant", "unknownField", "missingTitle", "longTitle"];

    [Theory]
    [MemberData(nameof(BrokenFields))]
    public async Task ImportAsync_EinFeldUngueltig_SpeichertAuchDieGueltigenNicht(string broken)
    {
        var file = LocalImportFiles.WithBroken(broken);
        var lists = (await Target.Lists.ListAsync(_ct)).Count;

        var outcome = await Importer(Target).ImportAsync(file, _ct);

        Assert.Equal(ImportStatus.Invalid, outcome.Status);
        Assert.Empty(await Target.Tasks.ListAsync(_ct));
        Assert.Empty(await Target.FolderRepository.ListAsync(_ct));
        Assert.Equal(lists, (await Target.Lists.ListAsync(_ct)).Count);
    }

    [Fact]
    public async Task ImportAsync_AndereFormatversion_MeldetVersion()
    {
        var file = Encoding.UTF8.GetBytes("""{"format":"huskety-export","formatVersion":2,"folders":[],"lists":[],"tasks":[]}""");

        var outcome = await Importer(Target).ImportAsync(file, _ct);

        Assert.Equal(ImportStatus.UnsupportedVersion, outcome.Status);
    }
}
