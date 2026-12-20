using Huskety.App.Infrastructure.Persistence;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Tests.Persistence;

public sealed class TransactionRollbackTests : IDisposable
{
    private const string _failingTitle = "boom";

    private readonly TestDatabase _database = new();
    private readonly TestClock _clock = new();

    public void Dispose() => _database.Dispose();

    private async Task PrepareAsync()
    {
        await _database.Migrator().MigrateAsync(CancellationToken.None);
        await using var connection = await _database.Connections.OpenAsync(CancellationToken.None);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            CREATE TRIGGER FailOnBoom BEFORE INSERT ON TodoLists WHEN NEW.Title = '{_failingTitle}'
            BEGIN SELECT RAISE(ABORT, 'Test-Fehler'); END;
            """;
        await command.ExecuteNonQueryAsync(CancellationToken.None);
    }

    [Fact]
    public async Task SaveAllAsync_ZweiterUpsertSchlaegtFehl_SpeichertNichts()
    {
        await PrepareAsync();
        var lists = new SqliteTodoListRepository(_database.Connections);
        var good = TodoList.Create("Gut", 0, _clock);
        var bad = TodoList.Create(_failingTitle, 1000, _clock);

        await Assert.ThrowsAsync<SqliteException>(() => lists.SaveAllAsync([good, bad], CancellationToken.None));

        Assert.Empty(await lists.ListAsync(CancellationToken.None));
    }

    [Fact]
    public async Task SaveWithTasksAsync_ListeSchlaegtFehl_BehaeltAufgabenUnveraendert()
    {
        await PrepareAsync();
        var lists = new SqliteTodoListRepository(_database.Connections);
        var tasks = new SqliteTaskRepository(_database.Connections);
        var list = TodoList.Create(_failingTitle, 0, _clock);
        var task = TodoTask.Create(list.Id, "Aufgabe", 0, _clock);
        await tasks.SaveAsync(task, CancellationToken.None);
        var deleted = task.MarkDeleted(_clock.GetUtcNow().AddMinutes(1));

        await Assert.ThrowsAsync<SqliteException>(() => lists.SaveWithTasksAsync(list, [deleted], CancellationToken.None));

        Assert.Equal(task, await tasks.FindAsync(task.Id, CancellationToken.None));
        Assert.Null(await lists.FindAsync(list.Id, CancellationToken.None));
    }
}
