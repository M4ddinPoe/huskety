using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>US-410: Beim Abmelden bleibt von den Daten des Kontos nichts auf dem Geraet.</summary>
internal sealed partial class SqliteSyncStore
{
    /// <summary>
    /// Loeschen loest keine Ausloeser aus (es gibt nur solche fuer INSERT und UPDATE), es wird also nichts vorgemerkt.
    /// Der Eingang entsteht beim naechsten Laden neu, wie nach einer neuen Installation. Notiz und Erinnerung sind Spalten
    /// der Aufgabe und gehen mit ihr.
    /// </summary>
    private const string _eraseSql = """
        DELETE FROM Steps;
        DELETE FROM ListMembers;
        DELETE FROM TodoTasks;
        DELETE FROM TodoLists;
        DELETE FROM Folders;
        DELETE FROM sync_pending;
        DELETE FROM sync_rejected;
        DELETE FROM sync_state;
        DELETE FROM note_version_counts;
        DELETE FROM shown_reminders;
        """;

    public async Task EraseAsync(CancellationToken cancellationToken)
    {
        await using var connection = await _connections.OpenAsync(cancellationToken);
        await using var transaction = (SqliteTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await ExecuteAsync(connection, transaction, _eraseSql, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
