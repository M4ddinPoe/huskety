using Microsoft.Data.Sqlite;

namespace Huskety.App.Tests.Persistence;

public sealed class ConnectionBusyTests
{
    [Fact]
    public async Task OpenAsync_SchreibsperreKurzGehalten_ZweiteVerbindungWartetStattZuScheitern()
    {
        using var database = new TestDatabase();
        var token = TestContext.Current.CancellationToken;
        await using var first = await database.Connections.OpenAsync(token);
        await using var second = await database.Connections.OpenAsync(token);
        await Exec(first, "CREATE TABLE Probe (Id INTEGER)", null, token);
        await using var transaction = (SqliteTransaction)await first.BeginTransactionAsync(token);
        await Exec(first, "INSERT INTO Probe VALUES (1)", transaction, token);

        var release = Task.Run(async () =>
        {
            await Task.Delay(300, token);
            await transaction.CommitAsync(token);
        }, token);
        await Exec(second, "INSERT INTO Probe VALUES (2)", null, token);
        await release;

        await using var count = second.CreateCommand();
        count.CommandText = "SELECT COUNT(*) FROM Probe";
        Assert.Equal(2L, await count.ExecuteScalarAsync(token));
    }

    private static async Task Exec(SqliteConnection connection, string sql, SqliteTransaction? transaction, CancellationToken token)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync(token);
    }
}
