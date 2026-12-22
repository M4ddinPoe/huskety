using System.Globalization;
using System.Text.RegularExpressions;

namespace Huskety.App.Infrastructure.Recognition;

/// <summary>
/// Feste Regeln fuer Tage (Deutsch und Englisch): heute, morgen, uebermorgen, Wochentage, "in 3 Tagen", "24.12." und "2026-12-24".
/// Wochentage und Daten ohne Jahr bedeuten den naechsten passenden Tag nach bzw. ab heute.
/// </summary>
internal static class DateRules
{
    private const RegexOptions _options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private const string _on = @"(?:(?:am|on)\s+)?";

    private static readonly TimeSpan _timeout = TimeSpan.FromMilliseconds(200);

    private static readonly Dictionary<string, int> _relativeDays = new(StringComparer.OrdinalIgnoreCase)
    {
        ["heute"] = 0,
        ["today"] = 0,
        ["morgen"] = 1,
        ["tomorrow"] = 1,
        ["übermorgen"] = 2,
        ["uebermorgen"] = 2,
        ["day after tomorrow"] = 2,
    };

    private static readonly Dictionary<string, DayOfWeek> _weekdays = new(StringComparer.OrdinalIgnoreCase)
    {
        ["montag"] = DayOfWeek.Monday,
        ["monday"] = DayOfWeek.Monday,
        ["dienstag"] = DayOfWeek.Tuesday,
        ["tuesday"] = DayOfWeek.Tuesday,
        ["mittwoch"] = DayOfWeek.Wednesday,
        ["wednesday"] = DayOfWeek.Wednesday,
        ["donnerstag"] = DayOfWeek.Thursday,
        ["thursday"] = DayOfWeek.Thursday,
        ["freitag"] = DayOfWeek.Friday,
        ["friday"] = DayOfWeek.Friday,
        ["samstag"] = DayOfWeek.Saturday,
        ["sonnabend"] = DayOfWeek.Saturday,
        ["saturday"] = DayOfWeek.Saturday,
        ["sonntag"] = DayOfWeek.Sunday,
        ["sunday"] = DayOfWeek.Sunday,
    };

    private static readonly Regex _relative = new(
        @"(?<!\w)(übermorgen|uebermorgen|day after tomorrow|heute|today|morgen|tomorrow)(?!\w)", _options, _timeout);

    private static readonly Regex _inDays = new(
        @"(?<!\w)in\s+(\d{1,3})\s+(tage|tagen|tag|wochen|woche|days|day|weeks|week)(?!\w)", _options, _timeout);

    private static readonly Regex _weekday = new(
        @"(?<!\w)(?:(am|on|next|nächsten|naechsten)\s+)?(" + string.Join('|', _weekdays.Keys) + @")(?!\w)", _options, _timeout);

    private static readonly Regex _numeric = new(
        @"(?<![\w.])" + _on + @"(\d{1,2})\.(\d{1,2})\.(\d{4})?(?!\w)", _options, _timeout);

    private static readonly Regex _iso = new(
        @"(?<![\w-])" + _on + @"(\d{4})-(\d{2})-(\d{2})(?![\w-])", _options, _timeout);

    /// <summary>Der am weitesten vorn stehende Treffer aller Regeln oder null.</summary>
    public static Hit<DateOnly>? Find(string text, DateOnly today) =>
        new[] { Relative(text, today), InDays(text, today), Weekday(text, today), Numeric(text, today), Iso(text) }
            .OfType<Hit<DateOnly>>()
            .MinBy(hit => hit.Index);

    private static Hit<DateOnly>? Relative(string text, DateOnly today)
    {
        var match = _relative.Match(text);
        return match.Success ? Of(match, today.AddDays(_relativeDays[match.Groups[1].Value])) : null;
    }

    private static Hit<DateOnly>? InDays(string text, DateOnly today)
    {
        var match = _inDays.Match(text);
        if (!match.Success)
        {
            return null;
        }

        var count = Number(match.Groups[1]);
        var weeks = char.ToLowerInvariant(match.Groups[2].Value[0]) == 'w';
        return Of(match, today.AddDays(weeks ? count * 7 : count));
    }

    private static Hit<DateOnly>? Weekday(string text, DateOnly today)
    {
        var match = _weekday.Match(text);
        if (!match.Success)
        {
            return null;
        }

        var target = _weekdays[match.Groups[2].Value];
        if (match.Groups[1].Success && !IsOn(match.Groups[1].Value))
        {
            return Of(match, InNextWeek(today, target));
        }

        var distance = (((int)target - (int)today.DayOfWeek) + 7) % 7;
        return Of(match, today.AddDays(distance == 0 ? 7 : distance));
    }

    private static bool IsOn(string prefix) =>
        prefix.Equals("am", StringComparison.OrdinalIgnoreCase) || prefix.Equals("on", StringComparison.OrdinalIgnoreCase);

    /// <summary>"next monday" / "naechsten Montag": der Wochentag in der Kalenderwoche (Montag bis Sonntag) nach der heutigen.</summary>
    private static DateOnly InNextWeek(DateOnly today, DayOfWeek target)
    {
        var sinceMonday = ((int)today.DayOfWeek + 6) % 7;
        var targetOffset = ((int)target + 6) % 7;
        return today.AddDays(7 - sinceMonday + targetOffset);
    }

    private static Hit<DateOnly>? Numeric(string text, DateOnly today)
    {
        var match = _numeric.Match(text);
        if (!match.Success)
        {
            return null;
        }

        var year = match.Groups[3].Success ? Number(match.Groups[3]) : (int?)null;
        return Resolve(Number(match.Groups[1]), Number(match.Groups[2]), year, today) is { } date ? Of(match, date) : null;
    }

    private static Hit<DateOnly>? Iso(string text)
    {
        var match = _iso.Match(text);
        return match.Success && Valid(Number(match.Groups[1]), Number(match.Groups[2]), Number(match.Groups[3])) is { } date
            ? Of(match, date)
            : null;
    }

    /// <summary>Ohne Jahr gilt der erste passende Tag ab heute (auch im naechsten Jahr, Schaltjahre eingeschlossen).</summary>
    private static DateOnly? Resolve(int day, int month, int? year, DateOnly today)
    {
        if (year is { } given)
        {
            return Valid(given, month, day);
        }

        for (var candidate = today.Year; candidate <= today.Year + 4; candidate++)
        {
            if (Valid(candidate, month, day) is { } date && date >= today)
            {
                return date;
            }
        }

        return null;
    }

    private static DateOnly? Valid(int year, int month, int day) =>
        year is >= 1 and <= 9999 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month)
            ? new DateOnly(year, month, day)
            : null;

    private static int Number(Group group) => int.Parse(group.Value, CultureInfo.InvariantCulture);

    private static Hit<DateOnly> Of(Match match, DateOnly date) => new(match.Index, match.Length, date);
}
