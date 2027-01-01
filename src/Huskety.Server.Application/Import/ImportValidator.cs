using Huskety.Contracts.Export;
using Huskety.Domain.Sync;
using Huskety.Server.Application.Todos;

namespace Huskety.Server.Application.Import;

/// <summary>
/// Prueft eine eingelesene Exportdatei, bevor etwas gespeichert wird. Fehler stehen je Feld, etwa <c>tasks[3].title</c>.
/// Werte, die der Server selbst exportieren kann (leere Namen, Uhrzeit ohne Tag), sind erlaubt, damit jede Sicherung wieder einspielbar ist.
/// </summary>
internal static class ImportValidator
{
    public static FieldErrors Validate(HusketyExport file)
    {
        var errors = new FieldErrors();
        if (file.Format != ExportFormat.Name || file.FormatVersion != ExportFormat.Version)
        {
            errors.Add("format", $"Must be {ExportFormat.Name} version {ExportFormat.Version}.");
        }

        if (file.Folders is null || file.Lists is null || file.Tasks is null)
        {
            errors.Add("body", "Needs folders, lists and tasks.");
            return errors;
        }

        var ids = new HashSet<Guid>();
        Each(file.Folders, "folders", errors, (folder, path) => CheckFolder(folder, path, ids, errors));
        Each(file.Lists, "lists", errors, (list, path) => CheckList(list, path, ids, errors));
        Each(file.Tasks, "tasks", errors, (task, path) => CheckTask(task, path, ids, errors));
        if (file.Lists.Count(list => list is { IsInbox: true }) != 1)
        {
            errors.Add("lists", "Exactly one list must be the inbox.");
        }

        return errors;
    }

    private static void Each<T>(IReadOnlyList<T> items, string name, FieldErrors errors, Action<T, string> check)
        where T : class
    {
        for (var index = 0; index < items.Count; index++)
        {
            var path = $"{name}[{index}]";
            if (items[index] is { } item)
            {
                check(item, path);
            }
            else
            {
                errors.Add(path, "Must not be null.");
            }
        }
    }

    private static void CheckFolder(ExportFolder folder, string path, HashSet<Guid> ids, FieldErrors errors)
    {
        CheckId(folder.Id, path, ids, errors);
        Required(folder.Name, $"{path}.name", Fields.NameMax, errors);
    }

    private static void CheckList(ExportList list, string path, HashSet<Guid> ids, FieldErrors errors)
    {
        CheckId(list.Id, path, ids, errors);
        Required(list.Name, $"{path}.name", Fields.NameMax, errors);
        Limit(list.Color, $"{path}.color", Fields.KeyMax, errors);
        Limit(list.Icon, $"{path}.icon", Fields.KeyMax, errors);
        if (!SortModes.IsKnown(list.SortMode))
        {
            errors.Add($"{path}.sortMode", "Must be manual or due.");
        }
    }

    private static void CheckTask(ExportTask task, string path, HashSet<Guid> ids, FieldErrors errors)
    {
        CheckId(task.Id, path, ids, errors);
        Required(task.Title, $"{path}.title", Fields.TitleMax, errors);
        Limit(task.Note, $"{path}.note", Fields.NoteMax, errors);
        Fields.Date(task.DueDate, $"{path}.dueDate", errors);
        Fields.Time(task.DueTime, $"{path}.dueTime", errors);
        Fields.Reminder(task.ReminderAt, $"{path}.reminderAt", errors);
    }

    /// <summary>Ids sind UUIDv7 wie bei jedem Anlegen und ueber alle Arten der Datei eindeutig.</summary>
    private static void CheckId(Guid id, string path, HashSet<Guid> ids, FieldErrors errors)
    {
        if (id.Version != 7 || !IsRfcVariant(id))
        {
            errors.Add($"{path}.id", "Must be a UUIDv7.");
        }
        else if (!ids.Add(id))
        {
            errors.Add($"{path}.id", "Appears more than once in the file.");
        }
    }

    /// <summary>RFC 4122: die obersten zwei Bits des Variantenbytes sind <c>10</c>.</summary>
    private static bool IsRfcVariant(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, bigEndian: true, out _);
        return (bytes[8] & 0xC0) == 0x80;
    }

    /// <summary>Pflichtfeld: muss vorhanden sein, darf aber leer sein (der Abgleich kann leere Namen anlegen).</summary>
    private static void Required(string? value, string field, int max, FieldErrors errors)
    {
        if (value is null)
        {
            errors.Add(field, "Is required.");
        }
        else
        {
            Limit(value, field, max, errors);
        }
    }

    private static void Limit(string? value, string field, int max, FieldErrors errors)
    {
        if (value?.Length > max)
        {
            errors.Add(field, $"Must have at most {max} characters.");
        }
    }
}
