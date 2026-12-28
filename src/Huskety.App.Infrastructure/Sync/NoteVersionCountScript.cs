namespace Huskety.App.Infrastructure.Sync;

/// <summary>
/// Schema-Skript fuer das nur lesbare Sync-Feld <c>noteVersionCount</c> (US-407). Es liegt nicht in <c>TodoTasks</c>,
/// damit die Ausloeser es nie zum Senden vormerken: Nur der Server setzt es. <c>ChangedAt</c> ist der Zeitstempel des Servers.
/// </summary>
internal static class NoteVersionCountScript
{
    public const string Sql = """
        CREATE TABLE note_version_counts (
            TaskId TEXT NOT NULL PRIMARY KEY,
            Count INTEGER NOT NULL,
            ChangedAt INTEGER NOT NULL
        );
        """;
}
