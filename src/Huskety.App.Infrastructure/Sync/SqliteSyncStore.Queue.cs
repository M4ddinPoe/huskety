using Huskety.Contracts;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

internal sealed partial class SqliteSyncStore
{
    private sealed record Marker(long Seq, string Kind, Guid Id, string Field, Guid? ChangeId);

    /// <summary>Reihenfolge: Ordner vor Listen vor Aufgaben, damit Verweise bekannt sind; Endgueltig-Loeschen zuletzt.</summary>
    private const string _selectMarkers = """
        SELECT Seq, Kind, EntityId, Field, ChangeId FROM sync_pending
        ORDER BY CASE Kind WHEN 'folder' THEN 0 WHEN 'list' THEN 1 ELSE 2 END,
                 CASE Field WHEN 'purged' THEN 1 ELSE 0 END, Seq
        LIMIT @Max
        """;

    private static async Task<List<Marker>> ReadMarkersAsync(SqliteConnection connection, int max, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = _selectMarkers;
        command.Parameters.AddWithValue("@Max", max);
        var markers = new List<Marker>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            markers.Add(new Marker(
                reader.GetInt64(0),
                reader.GetString(1),
                Guid.Parse(reader.GetString(2)),
                reader.GetString(3),
                reader.IsDBNull(4) ? null : Guid.Parse(reader.GetString(4))));
        }

        return markers;
    }

    private static async Task<Marker?> FindMarkerAsync(
        SqliteConnection connection, SqliteTransaction transaction, Guid changeId, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = "SELECT Seq, Kind, EntityId, Field, ChangeId FROM sync_pending WHERE ChangeId = @Id";
        command.Parameters.AddWithValue("@Id", changeId.ToString("D"));
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? new Marker(reader.GetInt64(0), reader.GetString(1), Guid.Parse(reader.GetString(2)), reader.GetString(3), changeId)
            : null;
    }

    /// <summary>
    /// Baut die Aenderungen aus dem aktuellen Stand der Eintraege. Vormerkungen ohne Eintrag, fuer den Eingang oder fuer Felder
    /// eines endgueltig geloeschten Eintrags (ausser dem Loeschen selbst) fallen weg. Die <c>ChangeId</c> wird gespeichert,
    /// bevor etwas gesendet wird; so traegt jede Wiederholung nach einem Abbruch dieselbe ID.
    /// </summary>
    private async Task<List<SyncChange>> BuildBatchAsync(
        SqliteConnection connection, List<Marker> markers, CancellationToken cancellationToken)
    {
        var snapshots = new Dictionary<(string, Guid), EntitySnapshot?>();
        var batch = new List<SyncChange>();
        var dropped = new List<long>();
        foreach (var marker in markers)
        {
            if (!snapshots.TryGetValue((marker.Kind, marker.Id), out var snapshot))
            {
                snapshot = await ReadSnapshotAsync(marker, cancellationToken);
                snapshots[(marker.Kind, marker.Id)] = snapshot;
            }

            var change = snapshot is null ? null : ChangeOf(marker, snapshot);
            if (change is null)
            {
                dropped.Add(marker.Seq);
                continue;
            }

            batch.Add(change);
            await AssignAsync(connection, marker, change.ChangeId, cancellationToken);
        }

        await DropAsync(connection, dropped, cancellationToken);
        return batch;
    }

    private async Task<EntitySnapshot?> ReadSnapshotAsync(Marker marker, CancellationToken cancellationToken) =>
        _kinds.TryGetValue(marker.Kind, out var kind) ? await kind.SnapshotAsync(marker.Id, cancellationToken) : null;

    private static SyncChange? ChangeOf(Marker marker, EntitySnapshot snapshot)
    {
        if (snapshot.IsInbox)
        {
            return null;
        }

        var id = marker.ChangeId ?? Guid.CreateVersion7();
        if (marker.Field == SyncKinds.PurgedField)
        {
            return snapshot.IsPurged
                ? new SyncChange(id, marker.Kind, marker.Id, marker.Field, SyncJson.Of(true), Valid(PurgeTime(snapshot)))
                : null;
        }

        var sendable = !snapshot.IsPurged || marker.Field == SyncKinds.DeletedField;
        return sendable && snapshot.Fields.TryGetValue(marker.Field, out var value)
            ? new SyncChange(id, marker.Kind, marker.Id, marker.Field, value.Value, Valid(value.At))
            : null;
    }

    /// <summary>Werte aus der Zeit vor dem Abgleich tragen den Zeitstempel 0, den der Server ablehnt; sie gelten als aeltestmoeglich.</summary>
    private static DateTimeOffset Valid(DateTimeOffset at) => at < DateTimeOffset.UnixEpoch ? DateTimeOffset.UnixEpoch : at;

    private static DateTimeOffset PurgeTime(EntitySnapshot snapshot) => snapshot.Fields.Values.Max(field => field.At);

    private static async Task AssignAsync(SqliteConnection connection, Marker marker, Guid changeId, CancellationToken cancellationToken)
    {
        if (marker.ChangeId is not null)
        {
            return;
        }

        await ExecuteAsync(
            connection,
            null,
            "UPDATE sync_pending SET ChangeId = @Id WHERE Seq = @Seq AND ChangeId IS NULL",
            cancellationToken,
            ("@Id", changeId.ToString("D")),
            ("@Seq", marker.Seq));
    }

    private static async Task DropAsync(SqliteConnection connection, List<long> sequences, CancellationToken cancellationToken)
    {
        foreach (var sequence in sequences)
        {
            await ExecuteAsync(connection, null, "DELETE FROM sync_pending WHERE Seq = @Seq", cancellationToken, ("@Seq", sequence));
        }
    }
}
