using System.Text.Json;
using Huskety.App.Infrastructure.Persistence;
using Huskety.App.Infrastructure.Sync;
using Huskety.App.Tests.Persistence;
using Huskety.Contracts;
using Huskety.Domain.Todos;

namespace Huskety.App.Tests.Sync;

/// <summary>Echte SQLite-Datenbank mit Repositories und Abgleichsspeicher fuer die Tests des Abgleichs.</summary>
internal sealed class SyncFixture : IDisposable
{
    private readonly TestDatabase _database = new();

    public SyncFixture()
    {
        Clock = new TestClock();
        _database.Migrator().MigrateAsync(CancellationToken.None).GetAwaiter().GetResult();
        Tasks = new SqliteTaskRepository(_database.Connections);
        Lists = new SqliteTodoListRepository(_database.Connections);
        Folders = new SqliteFolderRepository(_database.Connections);
        Store = new SqliteSyncStore(_database.Connections);
    }

    public TestClock Clock { get; }

    public ISqliteConnectionFactory Connections => _database.Connections;

    public SqliteTaskRepository Tasks { get; }

    public SqliteTodoListRepository Lists { get; }

    public SqliteFolderRepository Folders { get; }

    public SqliteSyncStore Store { get; }

    public CancellationToken Token { get; } = TestContext.Current.CancellationToken;

    /// <summary>Sendet alles Vorgemerkte und bestaetigt es, damit die Warteschlange leer ist.</summary>
    public async Task DrainAsync()
    {
        var batch = await Store.PrepareBatchAsync(SyncKinds.MaxPushChanges, Token);
        await Store.AcknowledgeAsync(batch.Select(change => new ChangeResult(change.ChangeId, SyncKinds.Accepted, null)).ToList(), Token);
    }

    /// <summary>Der Schluessel des Kontos aus <see cref="FakeSyncCredentials"/>.</summary>
    public const string Key = "server|anna";

    /// <summary>Die Wahl bei der ersten Anmeldung (US-409) ist getroffen: "uebernehmen".</summary>
    public SqliteSyncStore Adopted()
    {
        Store.AdoptLocalAsync(Key, Token).GetAwaiter().GetResult();
        return Store;
    }

    public static PulledChange Pulled(string kind, Guid id, string field, object? value, DateTimeOffset at, Guid device) =>
        new(kind, id, field, JsonSerializer.SerializeToElement(value), at, device.ToString("D"));

    public void Dispose() => _database.Dispose();
}
