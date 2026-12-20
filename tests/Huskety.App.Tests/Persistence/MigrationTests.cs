using Huskety.App.Infrastructure.Persistence;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Tests.Persistence;

public sealed class MigrationTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly TestClock _clock = new();

    public void Dispose() => _database.Dispose();

    private async Task<long> ReadVersionAsync()
    {
        await using var connection = await _database.Connections.OpenAsync(CancellationToken.None);
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";
        return (long)(await command.ExecuteScalarAsync())!;
    }

    [Fact]
    public async Task MigrateAsync_ZweimalAufgerufen_IstIdempotent()
    {
        var migrator = _database.Migrator();

        await migrator.MigrateAsync(CancellationToken.None);
        await migrator.MigrateAsync(CancellationToken.None);

        Assert.Equal(SchemaScripts.All.Count, await ReadVersionAsync());
    }

    [Fact]
    public async Task MigrateAsync_NeuesSkriptNachUpdate_BehaeltVorhandeneDaten()
    {
        await _database.Migrator().MigrateAsync(CancellationToken.None);
        var list = TodoList.Create("Einkauf", 0, _clock);
        var lists = new SqliteTodoListRepository(_database.Connections);
        await lists.SaveAsync(list, CancellationToken.None);

        var updated = SchemaScripts.All.Append("ALTER TABLE TodoLists ADD COLUMN Extra TEXT NULL;").ToList();
        await _database.Migrator(updated).MigrateAsync(CancellationToken.None);

        Assert.Equal(list, await lists.FindAsync(list.Id, CancellationToken.None));
        Assert.Equal(updated.Count, await ReadVersionAsync());
    }

    [Fact]
    public async Task MigrateAsync_ListeAusAltemSchema_BekommtStandardFarbeUndSymbol()
    {
        await _database.Migrator(SchemaScripts.All.Take(1).ToList()).MigrateAsync(CancellationToken.None);
        var id = Guid.NewGuid();
        await using (var connection = await _database.Connections.OpenAsync(CancellationToken.None))
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText = $"INSERT INTO TodoLists VALUES ('{id}', 1, 'Alt', 1, 0, 1, 0, 1)";
            await insert.ExecuteNonQueryAsync(CancellationToken.None);
        }

        await _database.Migrator().MigrateAsync(CancellationToken.None);

        var list = await new SqliteTodoListRepository(_database.Connections).FindAsync(id, CancellationToken.None)
            ?? throw new InvalidOperationException();
        Assert.Equal(("Alt", TodoList.DefaultColor, TodoList.DefaultIcon), (list.Title.Value, list.Color.Value, list.Icon.Value));
    }

    [Fact]
    public async Task MigrateAsync_AufgabeAusAltemSchema_BehaeltListeMitErstellzeitAlsStempel()
    {
        await _database.Migrator(SchemaScripts.All.Take(3).ToList()).MigrateAsync(CancellationToken.None);
        var listId = Guid.NewGuid();
        var taskId = Guid.NewGuid();
        await using (var connection = await _database.Connections.OpenAsync(CancellationToken.None))
        await using (var insert = connection.CreateCommand())
        {
            insert.CommandText = $"INSERT INTO TodoTasks VALUES ('{taskId}', 42, '{listId}', 'Alt', 1, NULL, 1, 0, 1, 1, 0, 0, NULL, 1, 0, 1, 0, 1)";
            await insert.ExecuteNonQueryAsync(CancellationToken.None);
        }

        await _database.Migrator().MigrateAsync(CancellationToken.None);

        var task = await new SqliteTaskRepository(_database.Connections).FindAsync(taskId, CancellationToken.None)
            ?? throw new InvalidOperationException();
        Assert.Equal((listId, new DateTimeOffset(42, TimeSpan.Zero)), (task.ListId.Value, task.ListId.UpdatedAt));
    }

    [Fact]
    public async Task MigrateAsync_FehlerhaftesSkript_RolltZurueckUndBehaeltVersion()
    {
        await _database.Migrator().MigrateAsync(CancellationToken.None);
        var broken = SchemaScripts.All.Append("ALTER TABLE TodoLists ADD COLUMN Ok TEXT; SELEKT kaputt;").ToList();

        await Assert.ThrowsAsync<SqliteException>(() => _database.Migrator(broken).MigrateAsync(CancellationToken.None));

        Assert.Equal(SchemaScripts.All.Count, await ReadVersionAsync());
    }

    [Fact]
    public async Task MigrateAsync_DatenbankNeuerAlsApp_BrichtAbStattDatenZuBeschaedigen()
    {
        var scripts = SchemaScripts.All.Append("SELECT 1;").ToList();
        await _database.Migrator(scripts).MigrateAsync(CancellationToken.None);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _database.Migrator().MigrateAsync(CancellationToken.None));
    }
}
