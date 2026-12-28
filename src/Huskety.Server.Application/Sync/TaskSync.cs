using Huskety.Contracts;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Sync;

/// <summary>
/// Felder einer Aufgabe im Abgleich. Ein Feld darf vor einem anderen ankommen (etwa die Uhrzeit vor dem Tag),
/// deshalb prueft der Abgleich keine Abhaengigkeiten zwischen Feldern.
/// </summary>
internal static class TaskSync
{
    /// <param name="now">Die Zeit des Servers: ab hier laufen die 30 Tage einer aufgehobenen Notizfassung.</param>
    public static Prepared<StoredTask> Prepare(string field, SyncValue value, DateTimeOffset at, string device, DateTimeOffset now) => field switch
    {
        "title" => PreparedChange.When<StoredTask>(
            value.TryRequiredText(Fields.TitleMax, out var title), task => task.MergeTitle(title, at, device)),
        "note" => PreparedChange.When<StoredTask>(
            value.TryOptionalText(Fields.NoteMax, false, out var note), task => task.MergeNote(note, at, device, now)),
        "listId" => PreparedChange.WhenReferencing<StoredTask>(
            value.TryId(out var list), SyncKinds.List, list, task => task.MergeList(list, at, device)),
        "dueDate" => PreparedChange.When<StoredTask>(value.TryDate(out var date), task => task.MergeDueDate(date, at, device)),
        "dueTime" => PreparedChange.When<StoredTask>(value.TryTime(out var time), task => task.MergeDueTime(time, at, device)),
        "reminderAt" => PreparedChange.When<StoredTask>(
            value.TryReminder(out var reminder), task => task.MergeReminder(reminder, at, device)),
        "completed" => PreparedChange.When<StoredTask>(value.TryFlag(out var done), task => task.MergeCompleted(done, at, device)),
        "sortOrder" => PreparedChange.When<StoredTask>(value.TryNumber(out var order), task => task.MergeSortOrder(order, at, device)),
        SyncKinds.DeletedField => PreparedChange.When<StoredTask>(
            value.TryFlag(out var deleted), task => task.MergeDeleted(deleted, at, device)),
        _ => PreparedChange.UnknownField<StoredTask>(),
    };

    public static IEnumerable<PulledChange> Read(StoredTask task)
    {
        yield return Pulled.Of(SyncKinds.Task, task.Id, "title", task.Title);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "note", task.Note);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "listId", task.ListId);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "dueDate", task.DueDate, Fields.FormatDate);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "dueTime", task.DueTime, Fields.FormatTime);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "reminderAt", task.ReminderAt, Fields.FormatReminder);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "completed", task.Completed);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "sortOrder", task.SortOrder);
        yield return Pulled.Of(SyncKinds.Task, task.Id, SyncKinds.DeletedField, task.Deleted);
        yield return Pulled.Of(SyncKinds.Task, task.Id, "noteVersionCount", task.NoteVersionCount);
    }
}
