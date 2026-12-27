using Huskety.App.Application.Sync;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Die Liste "Nicht abgeglichen" (<c>sync_rejected</c>): abgelehnte Aenderungen bleiben dauerhaft gespeichert, bis der Nutzer sie
/// erneut sendet oder verwirft. <c>Discarded = 1</c> merkt vor, dass der Serverstand des Feldes noch geholt werden muss.
/// </summary>
internal sealed partial class SqliteSyncStore
{
    private const string _select = "SELECT Kind, EntityId, Field, Reason FROM sync_rejected WHERE Discarded = @Discarded ORDER BY Kind, EntityId, Field";

    public Task<IReadOnlyList<SyncRejection>> GetRejectedAsync(CancellationToken cancellationToken) => ReadAsync(false, cancellationToken);

    public Task<IReadOnlyList<SyncRejection>> GetDiscardedAsync(CancellationToken cancellationToken) => ReadAsync(true, cancellationToken);

    public async Task RetryAsync(SyncRejection rejection, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await ForgetRejectionAsync(connection, transaction, rejection, cancellationToken);
        await ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO sync_pending (Kind, EntityId, Field) VALUES (@Kind, @Id, @Field) ON CONFLICT (Kind, EntityId, Field) DO UPDATE SET ChangeId = NULL",
            cancellationToken,
            ("@Kind", rejection.Kind),
            ("@Id", rejection.Id.ToString("D")),
            ("@Field", rejection.Field));
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DiscardAsync(SyncRejection rejection, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await ExecuteAsync(
            connection,
            null,
            "UPDATE sync_rejected SET Discarded = 1 WHERE Kind = @Kind AND EntityId = @Id AND Field = @Field",
            cancellationToken,
            ("@Kind", rejection.Kind),
            ("@Id", rejection.Id.ToString("D")),
            ("@Field", rejection.Field));
    }

    public async Task CompleteDiscardAsync(IReadOnlyList<SyncRejection> discarded, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        foreach (var rejection in discarded)
        {
            await ExecuteAsync(
                connection,
                transaction,
                "DELETE FROM sync_rejected WHERE Kind = @Kind AND EntityId = @Id AND Field = @Field AND Discarded = 1",
                cancellationToken,
                ("@Kind", rejection.Kind),
                ("@Id", rejection.Id.ToString("D")),
                ("@Field", rejection.Field));
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Eine neue Ablehnung desselben Feldes ersetzt die alte und macht eine vorgemerkte Verwerfung rueckgaengig.</summary>
    private static Task RecordRejectionAsync(
        SqliteConnection connection, SqliteTransaction transaction, SyncRejection rejection, CancellationToken cancellationToken) =>
        ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO sync_rejected (Kind, EntityId, Field, Reason, Discarded) VALUES (@Kind, @Id, @Field, @Reason, 0) "
            + "ON CONFLICT (Kind, EntityId, Field) DO UPDATE SET Reason = excluded.Reason, Discarded = 0",
            cancellationToken,
            ("@Kind", rejection.Kind),
            ("@Id", rejection.Id.ToString("D")),
            ("@Field", rejection.Field),
            ("@Reason", rejection.Reason));

    private static Task ForgetRejectionAsync(
        SqliteConnection connection, SqliteTransaction transaction, SyncRejection rejection, CancellationToken cancellationToken) =>
        ExecuteAsync(
            connection,
            transaction,
            "DELETE FROM sync_rejected WHERE Kind = @Kind AND EntityId = @Id AND Field = @Field AND Discarded = 0",
            cancellationToken,
            ("@Kind", rejection.Kind),
            ("@Id", rejection.Id.ToString("D")),
            ("@Field", rejection.Field));

    private async Task<IReadOnlyList<SyncRejection>> ReadAsync(bool discarded, CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = _select;
        command.Parameters.AddWithValue("@Discarded", discarded ? 1 : 0);
        var rejections = new List<SyncRejection>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            rejections.Add(new SyncRejection(reader.GetString(0), Guid.Parse(reader.GetString(1)), reader.GetString(2), reader.GetString(3)));
        }

        return rejections;
    }
}
