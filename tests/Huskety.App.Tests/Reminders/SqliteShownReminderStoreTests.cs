using Huskety.App.Application.Reminders;
using Huskety.App.Infrastructure.Persistence;
using Huskety.App.Tests.Persistence;

namespace Huskety.App.Tests.Reminders;

public sealed class SqliteShownReminderStoreTests : IDisposable
{
    private static readonly CancellationToken _none = CancellationToken.None;
    private static readonly DateTimeOffset _now = new(2026, 3, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTime _nine = new(2026, 3, 1, 9, 0, 0, DateTimeKind.Unspecified);
    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    private async Task<SqliteShownReminderStore> CreateAsync()
    {
        await _database.Migrator().MigrateAsync(_none);
        return new SqliteShownReminderStore(_database.Connections);
    }

    [Fact]
    public async Task FindAsync_GemerkteErinnerung_WirdGefunden()
    {
        var store = await CreateAsync();
        var shown = new ShownReminder(Guid.CreateVersion7(), _nine);
        await store.AddAsync([shown], _now, _none);

        var found = await new SqliteShownReminderStore(_database.Connections).FindAsync([shown], _none);

        Assert.Equal([shown], found);
    }

    [Fact]
    public async Task FindAsync_GleicheAufgabeAndereUhrzeit_WirdNichtGefunden()
    {
        var store = await CreateAsync();
        var taskId = Guid.CreateVersion7();
        await store.AddAsync([new ShownReminder(taskId, _nine)], _now, _none);

        var found = await store.FindAsync([new ShownReminder(taskId, _nine.AddMinutes(30))], _none);

        Assert.Empty(found);
    }

    [Fact]
    public async Task FindAsync_OhneErinnerungen_GibtNichtsZurueck()
    {
        var store = await CreateAsync();

        Assert.Empty(await store.FindAsync([], _none));
    }

    [Fact]
    public async Task AddAsync_ZweimalGemerkt_BleibtEinEintragMitNeuerZeit()
    {
        var store = await CreateAsync();
        var shown = new ShownReminder(Guid.CreateVersion7(), _nine);
        await store.AddAsync([shown], _now, _none);

        await store.AddAsync([shown], _now.AddDays(10), _none);
        await store.RemoveShownBeforeAsync(_now.AddDays(1), _none);

        Assert.Equal([shown], await store.FindAsync([shown], _none));
    }

    [Fact]
    public async Task RemoveShownBeforeAsync_EntferntNurAeltereEintraege()
    {
        var store = await CreateAsync();
        var old = new ShownReminder(Guid.CreateVersion7(), _nine);
        var recent = new ShownReminder(Guid.CreateVersion7(), _nine);
        await store.AddAsync([old], _now, _none);
        await store.AddAsync([recent], _now.AddDays(2), _none);

        await store.RemoveShownBeforeAsync(_now.AddDays(1), _none);

        Assert.Equal([recent], await store.FindAsync([old, recent], _none));
    }
}
