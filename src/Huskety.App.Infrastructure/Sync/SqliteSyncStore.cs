using System.Globalization;
using Huskety.App.Application.Abstractions;
using Huskety.App.Application.Sync;
using Huskety.App.Infrastructure.Persistence;
using Huskety.Contracts;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Warteschlange und Abgleichszustand in SQLite. Vorgemerkt wird von Ausloesern in der Datenbank (siehe
/// <see cref="SyncSchemaScript"/>), also in derselben Transaktion wie die Datenaenderung. Hier wird nur gesendet und bestaetigt.
/// </summary>
internal sealed partial class SqliteSyncStore : ISyncStore
{
    private readonly ISqliteConnectionFactory _connections;
    private readonly Dictionary<string, ISyncKind> _kinds;

    public SqliteSyncStore(ISqliteConnectionFactory connections)
    {
        _connections = connections;
        _kinds = new ISyncKind[]
        {
            new FolderSyncKind(new SqliteFolderRepository(connections)),
            new ListSyncKind(new SqliteTodoListRepository(connections)),
            new TaskSyncKind(new SqliteTaskRepository(connections)),
        }.ToDictionary(kind => kind.Kind);
    }

    public async Task<int> CountPendingAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        return Convert.ToInt32(await ScalarAsync(connection, "SELECT COUNT(*) FROM sync_pending", cancellationToken), CultureInfo.InvariantCulture);
    }

    public async Task<IReadOnlyList<SyncChange>> PrepareBatchAsync(int max, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        while (true)
        {
            var markers = await ReadMarkersAsync(connection, max, cancellationToken);
            if (markers.Count == 0)
            {
                return [];
            }

            var batch = await BuildBatchAsync(connection, markers, cancellationToken);
            if (batch.Count > 0)
            {
                return batch;
            }
        }
    }

    public async Task<IReadOnlyList<SyncRejection>> AcknowledgeAsync(
        IReadOnlyList<ChangeResult> results, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        var rejections = new List<SyncRejection>();
        foreach (var result in results)
        {
            var marker = await FindMarkerAsync(connection, transaction, result.ChangeId, cancellationToken);
            if (marker is null)
            {
                continue;
            }

            await ExecuteAsync(connection, transaction, "DELETE FROM sync_pending WHERE Seq = @Seq", cancellationToken, ("@Seq", marker.Seq));
            if (result.Status == SyncKinds.Rejected)
            {
                var rejection = new SyncRejection(marker.Kind, marker.Id, marker.Field, result.Reason ?? "unknown");
                await RecordRejectionAsync(connection, transaction, rejection, cancellationToken);
                rejections.Add(rejection);
            }
            else
            {
                await AdoptServerTimeAsync(connection, transaction, marker, result.ChangedAt, cancellationToken);
                await ForgetRejectionAsync(connection, transaction, new SyncRejection(marker.Kind, marker.Id, marker.Field, string.Empty), cancellationToken);
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return rejections;
    }

    public async Task<(long Cursor, DateTimeOffset? LastSyncAt)> GetCheckpointAsync(string key, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT Cursor, LastSyncAt FROM sync_state WHERE Key = @Key";
        command.Parameters.AddWithValue("@Key", key);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return (0, null);
        }

        var last = reader.IsDBNull(1) ? (DateTimeOffset?)null : new DateTimeOffset(reader.GetInt64(1), TimeSpan.Zero);
        return (reader.GetInt64(0), last);
    }

    public async Task SaveLastSyncAsync(string key, DateTimeOffset at, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await ExecuteAsync(
            connection,
            null,
            "INSERT INTO sync_state (Key, Cursor, LastSyncAt) VALUES (@Key, 0, @At) ON CONFLICT(Key) DO UPDATE SET LastSyncAt = excluded.LastSyncAt",
            cancellationToken,
            ("@Key", key),
            ("@At", at.UtcTicks));
    }

    public async Task ClearAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await ExecuteAsync(connection, transaction, "DELETE FROM sync_state; DELETE FROM sync_pending; DELETE FROM sync_rejected; DELETE FROM note_version_counts;", cancellationToken);
        await ExecuteAsync(connection, transaction, SyncSchemaScript.RequeueSql, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task<object?> ScalarAsync(SqliteConnection connection, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(cancellationToken);
    }

    private static async Task ExecuteAsync(
        SqliteConnection connection,
        SqliteTransaction? transaction,
        string sql,
        CancellationToken cancellationToken,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
