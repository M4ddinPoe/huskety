using System.Text.Json;
using Huskety.Contracts;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Todos;

internal sealed record TaskChanges(
    Change<Guid?> ListId,
    Change<string?> Title,
    Change<string?> Note,
    Change<string?> DueDate,
    Change<string?> DueTime,
    Change<string?> ReminderAt,
    Change<bool?> Completed,
    Change<long?> SortOrder)
{
    private static readonly string[] _fields =
        ["listId", "title", "note", "dueDate", "dueTime", "reminderAt", "completed", "sortOrder"];

    public static TaskChanges From(JsonElement body, FieldErrors errors)
    {
        var reader = new PatchReader(body, _fields, errors);
        return new(
            reader.Id("listId"),
            reader.Text("title"),
            reader.Text("note"),
            reader.Text("dueDate"),
            reader.Text("dueTime"),
            reader.Text("reminderAt"),
            reader.Flag("completed"),
            reader.Number("sortOrder"));
    }

    public static TaskChanges From(CreateTaskRequest request) => new(
        Changes.Of(request.ListId),
        Changes.Of(request.Title),
        Changes.Of(request.Note),
        Changes.Of(request.DueDate),
        Changes.Of(request.DueTime),
        Changes.Of(request.ReminderAt),
        Changes.Of(request.Completed),
        Changes.Of(request.SortOrder));

    /// <summary>Wendet die Aenderungen an. Die Liste muss vorher geprueft sein.</summary>
    public void Apply(StoredTask task, Stamp stamp, FieldErrors errors)
    {
        ApplyText(task, stamp, errors);
        ApplyDue(task, stamp, errors);
        ApplyState(task, stamp, errors);
    }

    private void ApplyText(StoredTask task, Stamp stamp, FieldErrors errors)
    {
        if (Title.Present && Fields.Required(Title.Value, "title", Fields.TitleMax, errors) is { } title)
        {
            task.Rename(title, stamp.Now, stamp.Device);
        }

        if (Note.Present)
        {
            task.SetNote(Fields.Optional(Note.Value, "note", Fields.NoteMax, errors), stamp.Now, stamp.Device);
        }
    }

    private void ApplyDue(StoredTask task, Stamp stamp, FieldErrors errors)
    {
        if (DueDate.Present)
        {
            task.SetDueDate(Fields.Date(DueDate.Value, "dueDate", errors), stamp.Now, stamp.Device);
        }

        if (DueTime.Present)
        {
            task.SetDueTime(Fields.Time(DueTime.Value, "dueTime", errors), stamp.Now, stamp.Device);
        }

        if (ReminderAt.Present)
        {
            task.SetReminder(Fields.Reminder(ReminderAt.Value, "reminderAt", errors), stamp.Now, stamp.Device);
        }

        DropTimeWithoutDate(task, stamp, errors);
    }

    /// <summary>Ohne Tag gibt es keine Uhrzeit: ein geleerter Tag leert sie mit, eine neue Uhrzeit ohne Tag ist ein Fehler.</summary>
    private void DropTimeWithoutDate(StoredTask task, Stamp stamp, FieldErrors errors)
    {
        if (task.DueDate.Value is not null || task.DueTime.Value is null)
        {
            return;
        }

        if (DueTime is { Present: true, Value: not null })
        {
            errors.Add("dueTime", "Needs a dueDate.");
        }
        else
        {
            task.SetDueTime(null, stamp.Now, stamp.Device);
        }
    }

    private void ApplyState(StoredTask task, Stamp stamp, FieldErrors errors)
    {
        if (ListId.Present)
        {
            task.MoveToList(ListId.Value, stamp.Now, stamp.Device);
        }

        if (Completed.Present)
        {
            if (Completed.Value is { } done)
            {
                task.SetCompleted(done, stamp.Now, stamp.Device);
            }
            else
            {
                errors.Add("completed", "Must not be null.");
            }
        }

        if (SortOrder.Present)
        {
            if (SortOrder.Value is { } order)
            {
                task.MoveTo(order, stamp.Now, stamp.Device);
            }
            else
            {
                errors.Add("sortOrder", "Must not be null.");
            }
        }
    }
}
