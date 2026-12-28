using System.Text.Json;
using Huskety.Contracts;
using Microsoft.Data.Sqlite;

namespace Huskety.App.Infrastructure.Sync;

internal sealed partial class SqliteSyncStore
{
    /// <summary>Name des nur lesbaren Sync-Feldes, das der Server fuer Aufgaben setzt (US-407).</summary>
    public const string NoteVersionCountField = "noteVersionCount";

    private static bool IsNoteVersionCount(PulledChange change) =>
        change.Kind == SyncKinds.Task && change.Field == NoteVersionCountField;

    /// <summary>
    /// Uebernimmt die Zahl der Fassungen, wenn sie neuer ist als die gespeicherte. Sie legt nie eine Aufgabe an und
    /// wird nie gesendet; ein ungueltiger Wert wird ignoriert, ein leerer gilt als 0.
    /// </summary>
    private static async Task ApplyNoteVersionCountAsync(
        SqliteConnection connection, SqliteTransaction transaction, PulledChange change, CancellationToken cancellationToken)
    {
        long count = 0;
        if (change.Value.ValueKind != JsonValueKind.Null && !SyncJson.TryLong(change.Value, out count))
        {
            return;
        }

        await ExecuteAsync(
            connection,
            transaction,
            "INSERT INTO note_version_counts (TaskId, Count, ChangedAt) VALUES (@Id, @Count, @At)"
            + " ON CONFLICT(TaskId) DO UPDATE SET Count = excluded.Count, ChangedAt = excluded.ChangedAt"
            + " WHERE excluded.ChangedAt >= note_version_counts.ChangedAt",
            cancellationToken,
            ("@Id", change.Id.ToString("D")),
            ("@Count", Math.Max(count, 0)),
            ("@At", change.ChangedAt.UtcTicks));
    }
}
