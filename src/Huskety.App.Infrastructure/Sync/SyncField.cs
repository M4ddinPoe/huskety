using Huskety.Contracts;

namespace Huskety.App.Infrastructure.Sync;

/// <summary>Ein abgeglichenes Feld: Eintragsart, Tabelle und Spalte in SQLite und Feldname der API.</summary>
internal sealed record SyncField(string Kind, string Table, string Column, string Name)
{
    /// <summary>Alle Felder, die mit dem Server abgeglichen werden. <c>Collapsed</c>, <c>CompletedExpanded</c> und <c>Repeat</c> bleiben lokal.</summary>
    public static IReadOnlyList<SyncField> All { get; } =
    [
        new(SyncKinds.Folder, "Folders", "Title", "name"),
        new(SyncKinds.Folder, "Folders", "SortOrder", "sortOrder"),
        new(SyncKinds.Folder, "Folders", "Deleted", SyncKinds.DeletedField),
        new(SyncKinds.List, "TodoLists", "Title", "name"),
        new(SyncKinds.List, "TodoLists", "SortOrder", "sortOrder"),
        new(SyncKinds.List, "TodoLists", "Deleted", SyncKinds.DeletedField),
        new(SyncKinds.List, "TodoLists", "Color", "color"),
        new(SyncKinds.List, "TodoLists", "Icon", "icon"),
        new(SyncKinds.List, "TodoLists", "FolderId", "folderId"),
        new(SyncKinds.List, "TodoLists", "Sort", "sortMode"),
        new(SyncKinds.Task, "TodoTasks", "Title", "title"),
        new(SyncKinds.Task, "TodoTasks", "Note", "note"),
        new(SyncKinds.Task, "TodoTasks", "ListId", "listId"),
        new(SyncKinds.Task, "TodoTasks", "DueDate", "dueDate"),
        new(SyncKinds.Task, "TodoTasks", "DueTime", "dueTime"),
        new(SyncKinds.Task, "TodoTasks", "ReminderAt", "reminderAt"),
        new(SyncKinds.Task, "TodoTasks", "Completed", "completed"),
        new(SyncKinds.Task, "TodoTasks", "SortOrder", "sortOrder"),
        new(SyncKinds.Task, "TodoTasks", "Deleted", SyncKinds.DeletedField),
    ];
}
