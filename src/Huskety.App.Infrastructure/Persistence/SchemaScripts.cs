namespace Huskety.App.Infrastructure.Persistence;

/// <summary>
/// Versionierte Schema-Skripte. Der Index plus 1 ist die Schemaversion (<c>PRAGMA user_version</c>).
/// Bestehende Skripte nie aendern, Neues nur als weiteres Skript anhaengen.
/// Zeit ist Unix-Millisekunden (UTC), Kennungen sind Text (UUIDv7), Wahrheitswerte 0/1.
/// </summary>
internal static class SchemaScripts
{
    public static IReadOnlyList<string> All { get; } = [_initial];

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
