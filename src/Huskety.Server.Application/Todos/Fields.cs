using System.Globalization;
using Huskety.Domain.Sync;

namespace Huskety.Server.Application.Todos;

/// <summary>Pruft und liest Feldwerte der API. Grenzwerte stehen in <c>docs/festlegungen.md</c>.</summary>
internal static class Fields
{
    public const int NameMax = FieldLimits.Name;
    public const int TitleMax = FieldLimits.Title;
    public const int NoteMax = FieldLimits.Note;
    public const int KeyMax = FieldLimits.Key;

    private const string _dateFormat = "yyyy-MM-dd";
    private const string _timeFormat = "HH:mm";
    private const string _reminderFormat = "yyyy-MM-dd'T'HH:mm";

    /// <summary>Pflichttext: getrimmt, nicht leer, hoechstens <paramref name="max"/> Zeichen. Bei Fehler <c>null</c>.</summary>
    public static string? Required(string? value, string field, int max, FieldErrors errors)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            errors.Add(field, "Must not be empty.");
            return null;
        }

        return WithinLimit(trimmed, field, max, errors);
    }

    /// <summary>Freiwilliger Text: leer wird zu <c>null</c>, sonst hoechstens <paramref name="max"/> Zeichen. Wird nicht getrimmt.</summary>
    public static string? Optional(string? value, string field, int max, FieldErrors errors) =>
        string.IsNullOrEmpty(value) ? null : WithinLimit(value, field, max, errors);

    public static DateOnly? Date(string? value, string field, FieldErrors errors)
    {
        if (value is null)
        {
            return null;
        }

        if (DateOnly.TryParseExact(value, _dateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        errors.Add(field, "Must be formatted as YYYY-MM-DD.");
        return null;
    }

    public static TimeOnly? Time(string? value, string field, FieldErrors errors)
    {
        if (value is null)
        {
            return null;
        }

        if (TimeOnly.TryParseExact(value, _timeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            return time;
        }

        errors.Add(field, "Must be formatted as HH:mm.");
        return null;
    }

    public static DateTime? Reminder(string? value, string field, FieldErrors errors)
    {
        if (value is null)
        {
            return null;
        }

        if (DateTime.TryParseExact(value, _reminderFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var at))
        {
            return at;
        }

        errors.Add(field, "Must be formatted as YYYY-MM-DDTHH:mm.");
        return null;
    }

    public static string? FormatDate(DateOnly? date) => date?.ToString(_dateFormat, CultureInfo.InvariantCulture);

    public static string? FormatTime(TimeOnly? time) => time?.ToString(_timeFormat, CultureInfo.InvariantCulture);

    public static string? FormatReminder(DateTime? at) => at?.ToString(_reminderFormat, CultureInfo.InvariantCulture);

    private static string? WithinLimit(string value, string field, int max, FieldErrors errors)
    {
        if (value.Length <= max)
        {
            return value;
        }

        errors.Add(field, $"Must have at most {max} characters.");
        return null;
    }
}
