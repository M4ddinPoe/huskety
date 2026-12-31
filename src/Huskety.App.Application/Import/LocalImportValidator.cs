using System.Globalization;
using Huskety.Contracts.Export;
using Huskety.Domain.Sync;

namespace Huskety.App.Application.Import;

/// <summary>
/// Prueft eine eingelesene Exportdatei im lokalen Modus mit denselben Regeln wie der Server (US-702a), bevor etwas gespeichert
/// wird: Ids sind UUIDv7 und in der Datei eindeutig, Pflichtfelder vorhanden (leer erlaubt), Grenzwerte eingehalten, Datumsformate
/// lesbar und genau ein Eingang. Die App zeigt nur "ungueltig", deshalb gibt es keine Fehler je Feld.
/// </summary>
internal static class LocalImportValidator
{
    private const string _dateFormat = "yyyy-MM-dd";
    private const string _timeFormat = "HH:mm";
    private const string _reminderFormat = "yyyy-MM-dd'T'HH:mm";

    public static bool IsValid(HusketyExport file)
    {
        if (file.Format != ExportFormat.Name || file.FormatVersion != ExportFormat.Version
            || file.Folders is null || file.Lists is null || file.Tasks is null)
        {
            return false;
        }

        var ids = new HashSet<Guid>();
        return file.Folders.All(folder => folder is not null && IsValid(folder, ids))
            && file.Lists.All(list => list is not null && IsValid(list, ids))
            && file.Tasks.All(task => task is not null && IsValid(task, ids))
            && file.Lists.Count(list => list.IsInbox) == 1;
    }

    private static bool IsValid(ExportFolder folder, HashSet<Guid> ids) =>
        IsNewId(folder.Id, ids) && Required(folder.Name, FieldLimits.Name);

    private static bool IsValid(ExportList list, HashSet<Guid> ids) =>
        IsNewId(list.Id, ids)
        && Required(list.Name, FieldLimits.Name)
        && Within(list.Color, FieldLimits.Key)
        && Within(list.Icon, FieldLimits.Key)
        && SortModes.IsKnown(list.SortMode);

    private static bool IsValid(ExportTask task, HashSet<Guid> ids) =>
        IsNewId(task.Id, ids)
        && Required(task.Title, FieldLimits.Title)
        && Within(task.Note, FieldLimits.Note)
        && Parses(task.DueDate, text => DateOnly.TryParseExact(text, _dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        && Parses(task.DueTime, text => TimeOnly.TryParseExact(text, _timeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
        && Parses(task.ReminderAt, text => DateTime.TryParseExact(text, _reminderFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out _));

    /// <summary>Ids sind UUIDv7 (Version 7, Variante RFC 4122) wie bei jedem Anlegen und ueber alle Arten der Datei eindeutig.</summary>
    private static bool IsNewId(Guid id, HashSet<Guid> ids) => id.Version == 7 && IsRfcVariant(id) && ids.Add(id);

    /// <summary>RFC 4122: die obersten zwei Bits des Variantenbytes sind <c>10</c>.</summary>
    private static bool IsRfcVariant(Guid id)
    {
        Span<byte> bytes = stackalloc byte[16];
        id.TryWriteBytes(bytes, bigEndian: true, out _);
        return (bytes[8] & 0xC0) == 0x80;
    }

    /// <summary>Pflichtfeld: muss vorhanden sein, darf aber leer sein (der Abgleich kann leere Namen anlegen).</summary>
    private static bool Required(string? value, int max) => value is not null && value.Length <= max;

    private static bool Within(string? value, int max) => value is null || value.Length <= max;

    private static bool Parses(string? value, Func<string, bool> parse) => value is null || parse(value);
}
