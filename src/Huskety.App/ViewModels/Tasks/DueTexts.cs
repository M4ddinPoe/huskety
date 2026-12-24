using System.Globalization;
using Huskety.App.Resources;

namespace Huskety.App.ViewModels.Tasks;

/// <summary>Faelligkeiten als kurzer Text, bezogen auf den heutigen Tag ("Gestern, 17:00", "Seit gestern").</summary>
internal static class DueTexts
{
    public static DateOnly Today(TimeProvider time) => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    /// <summary>Tag und freiwillige Uhrzeit, z. B. "Gestern, 17:00".</summary>
    public static string Summary(DateOnly day, TimeOnly? clock, DateOnly today) => WithClock(Day(day, today), clock);

    /// <summary>Kurzer Hinweis fuer die Aufgabenzeile, z. B. "Seit gestern".</summary>
    public static string Overdue(DateOnly day, TimeOnly? clock, DateOnly today) =>
        Strings.Format(nameof(Strings.OverdueShort), day == today && clock is { } time ? Clock(time) : Inline(day, today));

    /// <summary>Ausfuehrlicher Hinweis fuer die Details, z. B. "Ueberfaellig seit gestern, 17:00".</summary>
    public static string OverdueLong(DateOnly day, TimeOnly? clock, DateOnly today) =>
        Strings.Format(
            nameof(Strings.OverdueLong),
            day == today && clock is { } time ? Clock(time) : WithClock(Inline(day, today), clock));

    public static string Clock(TimeOnly clock) => clock.ToString("t", CultureInfo.CurrentCulture);

    private static string Day(DateOnly day, DateOnly today) => (day.DayNumber - today.DayNumber) switch
    {
        -1 => Strings.DayYesterday,
        0 => Strings.DayToday,
        1 => Strings.DayTomorrow,
        _ => Date(day),
    };

    private static string Inline(DateOnly day, DateOnly today) =>
        day == today.AddDays(-1) ? Strings.YesterdayInline : Date(day);

    private static string Date(DateOnly day) => day.ToString("d", CultureInfo.CurrentCulture);

    private static string WithClock(string text, TimeOnly? clock) => clock is { } time ? $"{text}, {Clock(time)}" : text;
}
