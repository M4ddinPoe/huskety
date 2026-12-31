using Huskety.Contracts.Export;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Import;

/// <summary>
/// Legt Eintraege aus einer Exportdatei an, wie es das Anlegen ueber die REST-API tut: jedes Feld mit dem Zeitpunkt des Imports
/// und der Kennung der Sitzung. Die Werte sind vorher geprueft (<see cref="ImportValidator"/>), Verweise vorher aufgeloest.
/// </summary>
internal static class ImportMapper
{
    public static StoredFolder ToFolder(ExportFolder source, Guid ownerId, Stamp stamp) =>
        StoredFolder.Create(source.Id, ownerId, source.Name, source.SortOrder, stamp.Now, stamp.Device);

    public static StoredList ToList(ExportList source, Guid ownerId, Guid? folderId, Stamp stamp)
    {
        var list = StoredList.Create(source.Id, ownerId, source.Name, stamp.Now, stamp.Device);
        list.MoveToFolder(folderId, stamp.Now, stamp.Device);
        list.SetColor(EmptyAsNull(source.Color), stamp.Now, stamp.Device);
        list.SetIcon(EmptyAsNull(source.Icon), stamp.Now, stamp.Device);
        list.SetSortMode(source.SortMode, stamp.Now, stamp.Device);
        list.MoveTo(source.SortOrder, stamp.Now, stamp.Device);
        return list;
    }

    public static StoredTask ToTask(ExportTask source, Guid ownerId, Guid? listId, Stamp stamp)
    {
        var task = StoredTask.Create(source.Id, ownerId, source.Title, stamp.Now, stamp.Device);
        var unused = new FieldErrors();
        task.MoveToList(listId, stamp.Now, stamp.Device);
        task.SetNote(EmptyAsNull(source.Note), stamp.Now, stamp.Device);
        task.SetDueDate(Fields.Date(source.DueDate, "dueDate", unused), stamp.Now, stamp.Device);
        task.SetDueTime(Fields.Time(source.DueTime, "dueTime", unused), stamp.Now, stamp.Device);
        task.SetReminder(Fields.Reminder(source.ReminderAt, "reminderAt", unused), stamp.Now, stamp.Device);
        task.SetCompleted(source.Completed, stamp.Now, stamp.Device);
        task.MoveTo(source.SortOrder, stamp.Now, stamp.Device);
        return task;
    }

    private static string? EmptyAsNull(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
