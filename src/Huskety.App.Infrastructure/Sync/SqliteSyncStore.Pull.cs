using Huskety.App.Application.Abstractions;
using Huskety.Contracts;
using Huskety.Domain.Todos;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

internal sealed partial class SqliteSyncStore
{
    public async Task<bool> ApplyPullAsync(
        string key,
        IReadOnlyList<PulledChange> changes,
        long? cursor,
        Guid deviceId,
        IReadOnlySet<FieldRef> forced,
        CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);

        // Das Schreiben der Sperre holt gleich die Schreibsperre der Datenbank: Lesen und Schreiben der Eintraege
        // laufen danach ohne Luecke, und die Ausloeser merken die abgeholten Werte nicht zum Senden vor.
        await ExecuteAsync(connection, transaction, "UPDATE sync_gate SET Suppress = 1", cancellationToken);
        var context = new SyncContext(deviceId, forced);
        var changed = false;
        foreach (var change in changes.Where(IsNoteVersionCount))
        {
            await ApplyNoteVersionCountAsync(connection, transaction, change, cancellationToken);
            changed = true;
        }

        foreach (var group in changes.Where(change => !IsNoteVersionCount(change)).GroupBy(change => (change.Kind, change.Id)))
        {
            if (_kinds.TryGetValue(group.Key.Kind, out var kind))
            {
                changed |= await kind.ApplyAsync(connection, transaction, group.Key.Id, group.ToList(), context, cancellationToken);
            }
        }

        await SaveCursorAsync(connection, transaction, key, cursor, cancellationToken);
        await ExecuteAsync(connection, transaction, "UPDATE sync_gate SET Suppress = 0", cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return changed;
    }

    public async Task ResetAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var inbox = TodoList.InboxIdFor(LocalUser.Id).ToString("D");
        await DeleteUnsentAsync(connection, transaction, "Folders", SyncKinds.Folder, null, cancellationToken);
        await DeleteUnsentAsync(connection, transaction, "TodoLists", SyncKinds.List, inbox, cancellationToken);
        await DeleteUnsentAsync(connection, transaction, "TodoTasks", SyncKinds.Task, null, cancellationToken);

        // Der vollstaendige Stand liefert die Zahl der Fassungen neu mit.
        await ExecuteAsync(connection, transaction, "DELETE FROM note_version_counts", cancellationToken);
        await SaveCursorAsync(connection, transaction, key, 0, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Verwirft den Bestand, behaelt aber alles, was noch gesendet werden muss, und den Eingang.</summary>
    private static Task DeleteUnsentAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string table,
        string kind,
        string? keep,
        CancellationToken cancellationToken) =>
        ExecuteAsync(
            connection,
            transaction,
            $"DELETE FROM {table} WHERE Id <> @Keep AND Id NOT IN (SELECT EntityId FROM sync_pending WHERE Kind = @Kind)"
            + " AND Id NOT IN (SELECT EntityId FROM sync_rejected WHERE Kind = @Kind AND Discarded = 0)",
            cancellationToken,
            ("@Keep", keep ?? string.Empty),
            ("@Kind", kind));

    private static async Task SaveCursorAsync(
        SqliteConnection connection, SqliteTransaction transaction, string key, long? cursor, CancellationToken cancellationToken)
    {
        if (cursor is null)
        {
            return;
        }

        await ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO sync_state (Key, Cursor, LastSyncAt) VALUES (@Key, @Cursor, NULL) ON CONFLICT(Key) DO UPDATE SET Cursor = excluded.Cursor",
            cancellationToken,
            ("@Key", key),
            ("@Cursor", cursor.Value));
    }
}
