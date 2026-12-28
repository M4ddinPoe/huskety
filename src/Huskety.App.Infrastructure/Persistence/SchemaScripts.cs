using Huskety.App.Infrastructure.Sync;

namespace Huskety.App.Infrastructure.Persistence;

/// <summary>
/// Versionierte Schema-Skripte. Der Index plus 1 ist die Schemaversion (<c>PRAGMA user_version</c>).
/// Bestehende Skripte nie aendern, Neues nur als weiteres Skript anhaengen.
/// Zeit ist UTC-Ticks (100 ns, UTC), Kennungen sind Text (UUIDv7), Wahrheitswerte 0/1.
/// </summary>
internal static class SchemaScripts
{
    public static IReadOnlyList<string> All { get; } =
        [_initial, _listAppearance, _folders, _inbox, _due, _taskSort, _completedSection, TaskFieldsScript.Sql, SyncSchemaScript.Sql, RejectedSchemaScript.Sql,
        NoteVersionCountScript.Sql, ShownRemindersScript.Sql];

    /// <summary>US-312: Ob der Bereich der erledigten Aufgaben je Liste aufgeklappt ist (0 = eingeklappt) mit eigenem Zeitstempel.</summary>
    private const string _completedSection = """
        ALTER TABLE TodoLists ADD COLUMN CompletedExpanded INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE TodoLists ADD COLUMN CompletedExpandedUpdatedAt INTEGER NOT NULL DEFAULT 0;
        """;

    /// <summary>US-311: Anzeigereihenfolge der Aufgaben je Liste (0 = eigene Reihenfolge, 1 = nach Datum) mit eigenem Zeitstempel.</summary>
    private const string _taskSort = """
        ALTER TABLE TodoLists ADD COLUMN Sort INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE TodoLists ADD COLUMN SortUpdatedAt INTEGER NOT NULL DEFAULT 0;
        """;

    /// <summary>
    /// US-308: Faelligkeit als Tag und freiwillige Uhrzeit (Wanduhrzeit ohne Zeitzone, Text "yyyy-MM-dd" und "HH:mm:ss"),
    /// Erinnerung als fester Tag mit Uhrzeit oder Minuten vor der Faelligkeit; hoechstens eine aktive Erinnerung je Aufgabe.
    /// Es gab noch keine Nutzerdaten, die alten Spalten entfallen ohne Uebernahme.
    /// </summary>
    private const string _due = """
        ALTER TABLE TodoTasks DROP COLUMN DueAt;
        ALTER TABLE TodoTasks DROP COLUMN DueAtUpdatedAt;
        ALTER TABLE TodoTasks ADD COLUMN DueDate TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN DueDateUpdatedAt INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE TodoTasks ADD COLUMN DueTime TEXT NULL;
        ALTER TABLE TodoTasks ADD COLUMN DueTimeUpdatedAt INTEGER NOT NULL DEFAULT 0;
        UPDATE TodoTasks SET DueDateUpdatedAt = CreatedAt, DueTimeUpdatedAt = CreatedAt;
        DELETE FROM Reminders;
        ALTER TABLE Reminders DROP COLUMN RemindAt;
        ALTER TABLE Reminders DROP COLUMN RemindAtUpdatedAt;
        ALTER TABLE Reminders ADD COLUMN TriggerDate TEXT NULL;
        ALTER TABLE Reminders ADD COLUMN TriggerTime TEXT NULL;
        ALTER TABLE Reminders ADD COLUMN TriggerMinutesBefore INTEGER NULL;
        ALTER TABLE Reminders ADD COLUMN TriggerUpdatedAt INTEGER NOT NULL DEFAULT 0;
        CREATE UNIQUE INDEX UX_Reminders_TaskId_Active ON Reminders (TaskId) WHERE Deleted = 0;
        """;

    /// <summary>US-306: Eingang (feste Liste) und die Listenzuordnung einer Aufgabe als Feld mit eigenem Zeitstempel.</summary>
    private const string _inbox = """
        ALTER TABLE TodoTasks ADD COLUMN ListIdUpdatedAt INTEGER NOT NULL DEFAULT 0;
        UPDATE TodoTasks SET ListIdUpdatedAt = CreatedAt;
        """;

    /// <summary>US-304: Ordner (eine Ebene) und die Zuordnung einer Liste zu einem Ordner.</summary>
    private const string _folders = """
        CREATE TABLE Folders (
            Id TEXT NOT NULL PRIMARY KEY,
            CreatedAt INTEGER NOT NULL,
            Title TEXT NOT NULL, TitleUpdatedAt INTEGER NOT NULL,
            SortOrder INTEGER NOT NULL, SortOrderUpdatedAt INTEGER NOT NULL,
            Collapsed INTEGER NOT NULL, CollapsedUpdatedAt INTEGER NOT NULL,
            Deleted INTEGER NOT NULL, DeletedUpdatedAt INTEGER NOT NULL
        );
        ALTER TABLE TodoLists ADD COLUMN FolderId TEXT NULL;
        ALTER TABLE TodoLists ADD COLUMN FolderIdUpdatedAt INTEGER NOT NULL DEFAULT 0;
        """;

    /// <summary>US-303: Farbe und Symbol je Liste, mit eigenem Zeitstempel fuer den Sync.</summary>
    private const string _listAppearance = """
        ALTER TABLE TodoLists ADD COLUMN Color TEXT NOT NULL DEFAULT '#7F91A5';
        ALTER TABLE TodoLists ADD COLUMN ColorUpdatedAt INTEGER NOT NULL DEFAULT 0;
        ALTER TABLE TodoLists ADD COLUMN Icon TEXT NOT NULL DEFAULT 'List';
        ALTER TABLE TodoLists ADD COLUMN IconUpdatedAt INTEGER NOT NULL DEFAULT 0;
        """;

    private const string _initial = """
        CREATE TABLE TodoLists (
            Id TEXT NOT NULL PRIMARY KEY,
            CreatedAt INTEGER NOT NULL,
            Title TEXT NOT NULL, TitleUpdatedAt INTEGER NOT NULL,
            SortOrder INTEGER NOT NULL, SortOrderUpdatedAt INTEGER NOT NULL,
            Deleted INTEGER NOT NULL, DeletedUpdatedAt INTEGER NOT NULL
        );

        CREATE TABLE TodoTasks (
            Id TEXT NOT NULL PRIMARY KEY,
            CreatedAt INTEGER NOT NULL,
            ListId TEXT NOT NULL,
            Title TEXT NOT NULL, TitleUpdatedAt INTEGER NOT NULL,
            DueAt INTEGER NULL, DueAtUpdatedAt INTEGER NOT NULL,
            Completed INTEGER NOT NULL, CompletedUpdatedAt INTEGER NOT NULL,
            RepeatInterval INTEGER NOT NULL, RepeatUnit INTEGER NOT NULL,
            RepeatWeekdays INTEGER NOT NULL, RepeatEndsAt INTEGER NULL,
            RepeatUpdatedAt INTEGER NOT NULL,
            SortOrder INTEGER NOT NULL, SortOrderUpdatedAt INTEGER NOT NULL,
            Deleted INTEGER NOT NULL, DeletedUpdatedAt INTEGER NOT NULL
        );
        CREATE INDEX IX_TodoTasks_ListId ON TodoTasks (ListId);

        CREATE TABLE Steps (
            Id TEXT NOT NULL PRIMARY KEY,
            CreatedAt INTEGER NOT NULL,
            TaskId TEXT NOT NULL,
            Title TEXT NOT NULL, TitleUpdatedAt INTEGER NOT NULL,
            Completed INTEGER NOT NULL, CompletedUpdatedAt INTEGER NOT NULL,
            SortOrder INTEGER NOT NULL, SortOrderUpdatedAt INTEGER NOT NULL,
            Deleted INTEGER NOT NULL, DeletedUpdatedAt INTEGER NOT NULL
        );
        CREATE INDEX IX_Steps_TaskId ON Steps (TaskId);

        CREATE TABLE Notes (
            Id TEXT NOT NULL PRIMARY KEY,
            CreatedAt INTEGER NOT NULL,
            TaskId TEXT NOT NULL,
            Text TEXT NOT NULL, TextUpdatedAt INTEGER NOT NULL,
            Deleted INTEGER NOT NULL, DeletedUpdatedAt INTEGER NOT NULL
        );
        CREATE INDEX IX_Notes_TaskId ON Notes (TaskId);

        CREATE TABLE Reminders (
            Id TEXT NOT NULL PRIMARY KEY,
            CreatedAt INTEGER NOT NULL,
            TaskId TEXT NOT NULL,
            RemindAt INTEGER NOT NULL, RemindAtUpdatedAt INTEGER NOT NULL,
            Deleted INTEGER NOT NULL, DeletedUpdatedAt INTEGER NOT NULL
        );
        CREATE INDEX IX_Reminders_TaskId ON Reminders (TaskId);

        CREATE TABLE ListMembers (
            Id TEXT NOT NULL PRIMARY KEY,
            CreatedAt INTEGER NOT NULL,
            ListId TEXT NOT NULL,
            UserId TEXT NOT NULL,
            Role INTEGER NOT NULL, RoleUpdatedAt INTEGER NOT NULL,
            Deleted INTEGER NOT NULL, DeletedUpdatedAt INTEGER NOT NULL
        );
        CREATE INDEX IX_ListMembers_ListId ON ListMembers (ListId);
        """;
}
