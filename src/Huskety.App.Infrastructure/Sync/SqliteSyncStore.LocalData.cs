using System.Globalization;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// US-409: Die Wahl "uebernehmen" oder "verwerfen" bei der ersten Anmeldung eines Kontos. Getroffen ist sie, sobald es fuer das
/// Konto eine Zeile in <c>sync_state</c> gibt; nach dem Abmelden (<see cref="ClearAsync"/>) faellt sie mit dem Zustand weg.
/// </summary>
internal sealed partial class SqliteSyncStore
{
    private const string _hasLocalSql = """
        SELECT EXISTS (SELECT 1 FROM Folders)
            OR EXISTS (SELECT 1 FROM TodoLists WHERE Id <> @Inbox)
            OR EXISTS (SELECT 1 FROM TodoTasks)
        """;

    /// <summary>Aufgaben ausserhalb des Papierkorbs: weder selbst geloescht noch in einer geloeschten Liste.</summary>
    private const string _countTasksSql = """
        SELECT COUNT(*) FROM TodoTasks t
        WHERE t.Deleted = 0 AND NOT EXISTS (SELECT 1 FROM TodoLists l WHERE l.Id = t.ListId AND l.Deleted = 1)
        """;

    private const string _decidedSql =
        "INSERT INTO sync_state (Key, Cursor, LastSyncAt) VALUES (@Key, 0, NULL) ON CONFLICT(Key) DO NOTHING";

    private const string _discardSql = """
        DELETE FROM Steps;
        DELETE FROM ListMembers WHERE ListId <> @Inbox;
        DELETE FROM TodoTasks;
        DELETE FROM TodoLists WHERE Id <> @Inbox;
        DELETE FROM Folders;
        DELETE FROM sync_pending;
        DELETE FROM sync_rejected;
        DELETE FROM note_version_counts;
        """;

    private static string InboxId => TodoList.InboxIdFor(LocalUser.Id).ToString("D");

    public async Task<int?> CountUndecidedAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        if (await CountAsync(connection, transaction, "SELECT COUNT(*) FROM sync_state WHERE Key = @Key", key, cancellationToken) > 0)
        {
            return null;
        }

        if (await CountAsync(connection, transaction, _hasLocalSql, key, cancellationToken) == 0)
        {
            // Nichts zu entscheiden: Was ab jetzt lokal entsteht, gehoert zum Konto.
            await ExecuteAsync(connection, transaction, _decidedSql, cancellationToken, ("@Key", key));
            await transaction.CommitAsync(cancellationToken);
            return null;
        }

        return await CountAsync(connection, transaction, _countTasksSql, key, cancellationToken);
    }

    public async Task AdoptLocalAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await ExecuteAsync(connection, null, _decidedSql, cancellationToken, ("@Key", key));
    }

    /// <summary>Wirkt nur, solange die Wahl offen ist: Nach "Uebernehmen" entfernt ein spaetes "Verwerfen" nichts mehr.</summary>
    public async Task DiscardLocalAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        if (await CountAsync(connection, transaction, "SELECT COUNT(*) FROM sync_state WHERE Key = @Key", key, cancellationToken) > 0)
        {
            return;
        }

        await ExecuteAsync(connection, transaction, _discardSql, cancellationToken, ("@Inbox", InboxId));
        await ExecuteAsync(connection, transaction, _decidedSql, cancellationToken, ("@Key", key));
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task<int> CountAsync(
        SqliteConnection connection, SqliteTransaction transaction, string sql, string key, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        command.Parameters.AddWithValue("@Key", key);
        command.Parameters.AddWithValue("@Inbox", InboxId);
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }
}
