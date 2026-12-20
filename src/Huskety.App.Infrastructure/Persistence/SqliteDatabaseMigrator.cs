using Huskety.App.Application.Abstractions;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>
/// Spielt fehlende Schema-Skripte der Reihe nach ein. Der Stand steht in <c>PRAGMA user_version</c>;
/// jedes Skript laeuft mit dem Hochzaehlen der Version in einer Transaktion, vorhandene Daten bleiben erhalten.
/// </summary>
internal sealed class SqliteDatabaseMigrator(ISqliteConnectionFactory connections, IReadOnlyList<string> scripts)
    : IDatabaseMigrator
{
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connections.OpenAsync(cancellationToken);
        var current = await ReadVersionAsync(connection, cancellationToken);
        if (current > scripts.Count)
        {
            throw new InvalidOperationException(
                $"Die Datenbank hat Schemaversion {current}, diese App kennt nur bis {scripts.Count}.");
        }

        for (var version = current + 1; version <= scripts.Count; version++)
        {
            await ApplyAsync(connection, version, cancellationToken);
        }
    }

    private static async Task<long> ReadVersionAsync(SqliteConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA user_version";
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), System.Globalization.CultureInfo.InvariantCulture);
    }

    private async Task ApplyAsync(SqliteConnection connection, long version, CancellationToken cancellationToken)
    {
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = scripts[(int)version - 1] + $"\nPRAGMA user_version = {version};";
        await command.ExecuteNonQueryAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
