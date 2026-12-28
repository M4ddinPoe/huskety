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
    /// bevor der Eintrag gelesen wird; so traegt jede Wiederholung nach einem Abbruch dieselbe ID. Jede Aenderung des Feldes
    /// setzt die <c>ChangeId</c> zurueck. Hat sie sich nach dem Lesen veraendert, passt der gelesene Wert nicht sicher zur ID:
    /// Die Vormerkung bleibt unberuehrt und kommt im naechsten Durchlauf mit neuer ID.
    /// </summary>
    private async Task<List<SyncChange>> BuildBatchAsync(
        SqliteConnection connection, List<Marker> markers, CancellationToken cancellationToken)
    {
        foreach (var marker in markers.Where(marker => marker.ChangeId is null))
        {
            await AssignAsync(connection, marker, cancellationToken);
        }

        var current = await ReadMarkersAsync(connection, markers.Count, cancellationToken);
        var snapshots = new Dictionary<(string, Guid), EntitySnapshot?>();
        foreach (var marker in current.Where(marker => !snapshots.ContainsKey((marker.Kind, marker.Id))))
        {
            snapshots[(marker.Kind, marker.Id)] = await ReadSnapshotAsync(marker, cancellationToken);
        }

        var after = await ReadMarkersAsync(connection, markers.Count, cancellationToken);
        var unchanged = after.ToDictionary(marker => marker.Seq, marker => marker.ChangeId);
        var batch = new List<SyncChange>();
        var dropped = new List<Marker>();
        foreach (var marker in current.Where(marker => marker.ChangeId is not null && unchanged.GetValueOrDefault(marker.Seq) == marker.ChangeId))
        {
            var snapshot = snapshots[(marker.Kind, marker.Id)];
            var change = snapshot is null ? null : ChangeOf(marker, snapshot);
            if (change is null)
            {
                dropped.Add(marker);
                continue;
            }

            batch.Add(change);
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

        var id = marker.ChangeId!.Value;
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

    /// <summary>
    /// Hat der Server den Zeitstempel einer vorgehenden Uhr begrenzt, gilt lokal derselbe Wert. Sonst wuerde dieses Geraet mit dem
    /// zu spaeten Zeitstempel spaetere Aenderungen anderer Geraete dauerhaft ueberstimmen. Die Sperre verhindert erneutes Vormerken.
    /// </summary>
    private static async Task AdoptServerTimeAsync(
        SqliteConnection connection, SqliteTransaction transaction, Marker marker, DateTimeOffset? serverTime, CancellationToken cancellationToken)
    {
        var field = SyncField.All.FirstOrDefault(item => item.Kind == marker.Kind && item.Name == marker.Field);
        if (serverTime is null || field is null)
        {
            return;
        }

        await ExecuteAsync(connection, transaction, "UPDATE sync_gate SET Suppress = 1", cancellationToken);
        await ExecuteAsync(
            connection,
            transaction,
            $"UPDATE {field.Table} SET {field.Column}UpdatedAt = @At WHERE Id = @Id AND {field.Column}UpdatedAt > @At",
            cancellationToken,
            ("@At", serverTime.Value.UtcTicks),
            ("@Id", marker.Id.ToString("D")));
        await ExecuteAsync(connection, transaction, "UPDATE sync_gate SET Suppress = 0", cancellationToken);
    }

    private static async Task AssignAsync(SqliteConnection connection, Marker marker, CancellationToken cancellationToken) =>
        await ExecuteAsync(
            connection,
            null,
            "UPDATE sync_pending SET ChangeId = @Id WHERE Seq = @Seq AND ChangeId IS NULL",
            cancellationToken,
            ("@Id", Guid.CreateVersion7().ToString("D")),
            ("@Seq", marker.Seq));

    private static async Task DropAsync(SqliteConnection connection, List<Marker> markers, CancellationToken cancellationToken)
    {
        foreach (var marker in markers)
        {
            await ExecuteAsync(
                connection,
                null,
                "DELETE FROM sync_pending WHERE Seq = @Seq AND ChangeId = @Id",
                cancellationToken,
                ("@Seq", marker.Seq),
                ("@Id", marker.ChangeId!.Value.ToString("D")));
        }
    }
}
